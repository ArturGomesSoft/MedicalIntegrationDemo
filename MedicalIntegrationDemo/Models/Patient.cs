using System;
using System.Collections.Generic;
using System.Text;

namespace MedicalIntegrationDemo.Models
{
    public class Patient
    {
        public int Id { get; set; }

        // Patient identifier assigned by the source system
        public string PatientIdentifier { get; set; } = string.Empty;

        // Authority responsible for assigning the patient identifier
        public string AssigningAuthority { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        public DateOnly? DateOfBirth { get; set; }

        public string? Sex { get; set; }

        // Navigation property for the patient's imaging orders
        public ICollection<ImagingOrder> ImagingOrders { get; set; } = new List<ImagingOrder>();

    }
}
