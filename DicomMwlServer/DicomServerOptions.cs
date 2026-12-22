using System;
using System.Collections.Generic;
using System.Text;

namespace DicomMwlServer
{
    public class DicomServerOptions
    {
        public const string SectionName = "DicomServer";
        public string AeTitle { get; set; } = "MWL_SCP";
        public int Port { get; set; } = 11112;
    }
}
