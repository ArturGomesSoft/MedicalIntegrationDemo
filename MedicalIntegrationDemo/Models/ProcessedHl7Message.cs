using System;
using System.Collections.Generic;
using System.Text;

namespace MedicalIntegrationDemo.Models
{
    public class ProcessedHl7Message
    {
        public int Id { get; set; }

        // HL7 sending application (MSH-3)
        public string SendingApplication { get; set; } = string.Empty;

        // HL7 sending facility (MSH-4)
        public string SendingFacility { get; set; } = string.Empty;

        // Original HL7 message control ID (MSH-10)
        public string MessageControlId { get; set; } = string.Empty;

        public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;

        // Processing result: AA, AE, or AR
        public string AcknowledgmentCode { get; set; } = string.Empty;

        // Original acknowledgment, useful when handling retransmissions
        public string? AcknowledgmentMessage { get; set; }
    }
}
