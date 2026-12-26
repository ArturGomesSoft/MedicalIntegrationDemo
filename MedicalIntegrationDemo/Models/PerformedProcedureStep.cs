using System;
using System.Collections.Generic;
using System.Text;

namespace MedicalIntegrationDemo.Models
{
    public class PerformedProcedureStep
    {

        public int Id { get; set; }

        // Unique DICOM SOP Instance UID identifying this MPPS
        public string SopInstanceUid { get; set; } = string.Empty;

        // Current performed procedure status
        public MppsStatus Status { get; set; } = MppsStatus.InProgress; // "IN PROGRESS";

        // AE Title of the modality performing the procedure
        public string ModalityAeTitle { get; set; } = string.Empty;

        // Date and time when the procedure started
        public DateTime StartedAtUtc { get; set; }

        // Date and time when the procedure finished
        public DateTime? CompletedAtUtc { get; set; }

        // Foreign key to the originating RIS imaging order
        public int ImagingOrderId { get; set; }

        // Navigation property to the imaging order
        public ImagingOrder ImagingOrder { get; set; } = null!;

    }
}
