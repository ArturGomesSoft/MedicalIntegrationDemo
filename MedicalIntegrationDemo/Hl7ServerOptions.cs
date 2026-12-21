using System;
using System.Collections.Generic;
using System.Text;

namespace MedicalIntegrationDemo
{
    
    public sealed class Hl7ServerOptions
    {
        public const string SectionName = "Hl7Server";
        public string Host { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 2575;
    }

}
