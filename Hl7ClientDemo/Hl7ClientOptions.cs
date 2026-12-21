using System;
using System.Collections.Generic;
using System.Text;

namespace Hl7ClientDemo
{
    public sealed class Hl7ClientOptions
    {
        public const string SectionName = "Hl7Client";
        public string Host { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 2575;
        public int AckTimeoutSeconds { get; set; } = 10;
        public int MaxAckSizeBytes { get; set; } = 65536;
    }
}
