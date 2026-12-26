using System;
using System.Collections.Generic;
using System.Text;

namespace MedicalIntegrationDemo.Models
{
    public class ImagingOrder
    {
        public int Id { get; set; }

        // Order identifier assigned by the requesting system (ORC-2)
        public string PlacerOrderNumber { get; set; } = string.Empty;

        // Order identifier assigned by the performing system (ORC-3)
        public string? FillerOrderNumber { get; set; }

        // HL7 order control code (e.g., NW, CA)
        public string OrderControl { get; set; } = string.Empty;

        // Requested imaging procedure (OBR-4)
        public string ProcedureCode { get; set; } = string.Empty;
        public string ProcedureDescription { get; set; } = string.Empty;

        // Accession number used to correlate RIS orders with DICOM studies
        public string? AccessionNumber { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        // Foreign key to the patient
        public int PatientId { get; set; }

        public Patient Patient { get; set; } = null!;

        // Imaging modality (CT, MR, US, etc.)
        public string? Modality { get; set; }

        // Scheduled examination date and time
        public DateTime? ScheduledDateTime { get; set; }

        // Scheduled procedure step identifier
        public string? ScheduledProcedureStepId { get; set; }

        public ICollection<PerformedProcedureStep> PerformedProcedureSteps { get; set; } = new List<PerformedProcedureStep>();

    }
}
