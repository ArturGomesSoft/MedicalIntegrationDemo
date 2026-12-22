using NHapi.Base.Parser;
using NHapi.Model.V25.Message;
using System;
using System.Collections.Generic;
using System.Text;
using MedicalIntegrationDemo.Data;
using Microsoft.Extensions.DependencyInjection;
using MedicalIntegrationDemo.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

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

            // Extract the message identity for duplicate detection
            string sendingApplication = orderMessage.MSH.SendingApplication.NamespaceID.Value ?? string.Empty;

            string sendingFacility = orderMessage.MSH.SendingFacility.NamespaceID.Value ?? string.Empty;

            string messageControlId = orderMessage.MSH.MessageControlID.Value ?? throw new InvalidDataException("Missing HL7 message control ID.");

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

            // Check whether this HL7 message has already been processed
            var existingMessage = await db.ProcessedHl7Messages
                .AsNoTracking()
                .FirstOrDefaultAsync(m =>
                    m.SendingApplication == sendingApplication &&
                    m.SendingFacility == sendingFacility &&
                    m.MessageControlId == messageControlId, cancellationToken);

            if (existingMessage is not null)
            {
                Console.WriteLine($"Duplicate HL7 message detected: {messageControlId}");
                return existingMessage.AcknowledgmentMessage ?? throw new InvalidDataException("Previously processed message has no stored ACK.");
            }

            // Start a transaction for the patient, order, and message record
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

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

            // Generate the acknowledgment for the processed message
            string ackId = $"ACK{Guid.NewGuid():N}"[..20];

            string ack =
                $"MSH|^~\\&|RIS|RADIOLOGIA|HIS|HOSPITAL|" +
                $"{DateTime.UtcNow:yyyyMMddHHmmss}||ACK^O01|" +
                $"{ackId}|P|2.5\r" +
                $"MSA|AA|{messageControlId}\r";

            // Store the message identity and acknowledgment
            db.ProcessedHl7Messages.Add(new ProcessedHl7Message
            {
                SendingApplication = sendingApplication,
                SendingFacility = sendingFacility,
                MessageControlId = messageControlId,
                ReceivedAtUtc = DateTime.UtcNow,
                AcknowledgmentCode = "AA",
                AcknowledgmentMessage = ack
            });

            // Persist changes to the database
            try
            {
                // Persist the patient, order, and message record atomically
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqliteException sqliteEx &&
                      sqliteEx.SqliteErrorCode == 19 &&
                      sqliteEx.SqliteExtendedErrorCode is 2067 or 1555)
            {
                // Release the failed transaction before reading committed data
                await transaction.RollbackAsync(CancellationToken.None);

                string? storedAck = await FindStoredAckAsync(sendingApplication,
                                                             sendingFacility,
                                                             messageControlId,
                                                             cancellationToken);

                if (storedAck is not null)
                {
                    Console.WriteLine($"Concurrent duplicate detected: {messageControlId}");
                    return storedAck;
                }
                // The uniqueness conflict was unrelated to this message
                throw;
            }
            Console.WriteLine($"Imaging order '{placerOrderNumber}' saved successfully.");

            return ack;
        }


        private async Task<string?> FindStoredAckAsync(string sendingApplication,
                                                       string sendingFacility,
                                                       string messageControlId,
                                                       CancellationToken cancellationToken)
        {
            // Use a fresh DbContext to retrieve a committed acknowledgment
            using var scope = _scopeFactory.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<RisDbContext>();

            return await db.ProcessedHl7Messages
                .AsNoTracking()
                .Where(m =>
                    m.SendingApplication == sendingApplication &&
                    m.SendingFacility == sendingFacility &&
                    m.MessageControlId == messageControlId)
                .Select(m => m.AcknowledgmentMessage)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
