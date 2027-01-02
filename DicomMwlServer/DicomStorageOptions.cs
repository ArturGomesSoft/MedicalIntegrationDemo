using System;
using System.Collections.Generic;
using System.Text;

namespace DicomMwlServer
{
    public sealed class DicomStorageOptions
    {
        public const string SectionName = "DicomStorage";

        public string RootPath { get; set; } = string.Empty;

        public int MaxInstanceSizeMB { get; set; } = 512;

    }
}
