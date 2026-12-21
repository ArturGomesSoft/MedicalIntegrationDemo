using NHapi.Base.Parser;
using NHapi.Model.V25.Message;
using System;
using System.Collections.Generic;
using System.Text;

namespace MedicalIntegrationDemo
{
    public sealed class Hl7MessageProcessor
    {
        private readonly PipeParser _parser = new();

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
    }
}
