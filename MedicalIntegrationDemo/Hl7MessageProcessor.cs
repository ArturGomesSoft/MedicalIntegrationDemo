using NHapi.Base.Parser;
using NHapi.Model.V25.Message;
using System;
using System.Collections.Generic;
using System.Text;
using MedicalIntegrationDemo.Data;
using Microsoft.Extensions.DependencyInjection;
using MedicalIntegrationDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace MedicalIntegrationDemo
{
    public sealed class Hl7MessageProcessor(IServiceScopeFactory scopeFactory)
    {
        private readonly PipeParser _parser = new();
        private readonly IServiceScopeFactory _scopeFactory = scopeFactory;

        public string Process(string hl7)
        {
            // Parse the incoming HL7 message
            var message = _parser.Parse(hl7);

            if (message is not ORM_O01 orderMessage)
            {
                throw new NotSupportedException("Only ORM^O01 messages are supported.");
            }

            // Extract patient information
            var patient = orderMessage.PATIENT.PID;

            string patientId = patient.GetPatientIdentifierList(0).IDNumber.Value;

            // Extract order information
            var order = orderMessage.GetORDER(0);

            string orderId = order.ORC.PlacerOrderNumber.EntityIdentifier.Value;

            string examCode = order.ORDER_DETAIL.OBR.UniversalServiceIdentifier.Identifier.Value;

            Console.WriteLine($"Patient: {patientId}");
            Console.WriteLine($"Order: {orderId}");
            Console.WriteLine($"Exam: {examCode}");
            Console.WriteLine(" ");

            // Create a short ACK identifier (max 20 characters)
            string ackId = $"ACK{Guid.NewGuid():N}"[..20];

            string originalMessageId = orderMessage.MSH.MessageControlID.Value;

            // Build the HL7 acknowledgment message
            string ack =
                $"MSH|^~\\&|RIS|RADIOLOGIA|HIS|HOSPITAL|" +
                $"{DateTime.UtcNow:yyyyMMddHHmmss}||ACK^O01|" +
                $"{ackId}|P|2.5\r" +
                $"MSA|AA|{originalMessageId}\r";
            return ack;
        }

        public async Task<string> ProcessAsync(string hl7, CancellationToken cancellationToken = default)
        {
            // Parse the incoming HL7 message
            var message = _parser.Parse(hl7);

            if (message is not ORM_O01 orderMessage)
            {
                throw new NotSupportedException("Only ORM^O01 messages are supported.");
            }

            // Extract patient information
            var pid = orderMessage.PATIENT.PID;

            string patientIdentifier = pid.GetPatientIdentifierList(0).IDNumber.Value;

            string assigningAuthority = pid.GetPatientIdentifierList(0).AssigningAuthority.NamespaceID.Value ?? "UNKNOWN";

            string firstName = pid.GetPatientName(0).GivenName.Value ?? string.Empty;

            string lastName = pid.GetPatientName(0).FamilyName.Surname.Value ?? string.Empty;

            // Extract order information
            var order = orderMessage.GetORDER(0);

            string placerOrderNumber = order.ORC.PlacerOrderNumber.EntityIdentifier.Value;

            string orderControl = order.ORC.OrderControl.Value;

            string procedureCode = order.ORDER_DETAIL.OBR.UniversalServiceIdentifier.Identifier.Value;

            string procedureDescription = order.ORDER_DETAIL.OBR.UniversalServiceIdentifier.Text.Value ?? string.Empty;

            // Create a DI scope for this message
            using var scope = _scopeFactory.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<RisDbContext>();

            // Find the patient by its external identifier
            var patient = await db.Patients
                .FirstOrDefaultAsync(p => p.PatientIdentifier == patientIdentifier && p.AssigningAuthority == assigningAuthority,
                cancellationToken);

            if (patient is null)
            {
                // Create the patient if it does not exist
                patient = new Patient
                {
                    PatientIdentifier = patientIdentifier,
                    AssigningAuthority = assigningAuthority,
                    FirstName = firstName,
                    LastName = lastName
                };

                db.Patients.Add(patient);
            }

            // Create the imaging order
            var imagingOrder = new ImagingOrder
            {
                Patient = patient,
                PlacerOrderNumber = placerOrderNumber,
                OrderControl = orderControl,
                ProcedureCode = procedureCode,
                ProcedureDescription = procedureDescription
            };

            db.ImagingOrders.Add(imagingOrder);

            // Persist changes to the database
            await db.SaveChangesAsync(cancellationToken);

            Console.WriteLine($"Imaging order '{placerOrderNumber}' saved successfully.");

            // Generate an acknowledgment after successful persistence
            string ackId = $"ACK{Guid.NewGuid():N}"[..20];

            string originalMessageId = orderMessage.MSH.MessageControlID.Value;

            string ack =
                $"MSH|^~\\&|RIS|RADIOLOGIA|HIS|HOSPITAL|" +
                $"{DateTime.UtcNow:yyyyMMddHHmmss}||ACK^O01|" +
                $"{ackId}|P|2.5\r" +
                $"MSA|AA|{originalMessageId}\r";

            return ack;
        }

    }
}
