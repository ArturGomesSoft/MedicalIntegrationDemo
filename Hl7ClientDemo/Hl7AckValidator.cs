using NHapi.Base.Parser;
using NHapi.Model.V25.Message;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hl7ClientDemo
{
    public sealed class Hl7AckValidator
    {
        private readonly PipeParser _parser = new();

        public void Validate(string ackText, string originalMessageId)
        {
            // Parse the HL7 acknowledgment
            var message = _parser.Parse(ackText);

            if (message is not ACK ack)
            {
                throw new InvalidDataException("The received HL7 message is not an ACK.");
            }

            // Extract the acknowledgment code and original message ID
            string? acknowledgmentCode = ack.MSA.AcknowledgmentCode.Value;

            string? acknowledgedMessageId = ack.MSA.MessageControlID.Value;

            // Verify that the ACK belongs to the original message
            if (acknowledgedMessageId != originalMessageId)
            {
                throw new InvalidDataException($"ACK message ID mismatch. Expected '{originalMessageId}', received '{acknowledgedMessageId}'.");
            }

            // Evaluate the acknowledgment result
            switch (acknowledgmentCode)
            {
                case "AA":
                    Console.WriteLine("ACK accepted: HL7 message processed successfully.");
                    break;

                case "AE":
                    throw new InvalidOperationException("HL7 application error reported by the RIS.");

                case "AR":
                    throw new InvalidOperationException("HL7 message rejected by the RIS.");

                default:
                    throw new InvalidDataException($"Unsupported ACK code: {acknowledgmentCode}");
            }
        }
    }
}
