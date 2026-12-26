using MedicalIntegrationDemo.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace DicomMwlServer
{
    public static class MppsStatusConverter
    {
        public static MppsStatus FromDicom(string value)
        {
            return value switch
            {
                "IN PROGRESS" => MppsStatus.InProgress,
                "COMPLETED" => MppsStatus.Completed,
                "DISCONTINUED" => MppsStatus.Discontinued,

                _ => throw new ArgumentException(
                    $"Invalid DICOM MPPS status: {value}")
            };
        }

        public static string ToDicom(MppsStatus status)
        {
            return status switch
            {
                MppsStatus.InProgress => "IN PROGRESS",
                MppsStatus.Completed => "COMPLETED",
                MppsStatus.Discontinued => "DISCONTINUED",

                _ => throw new ArgumentOutOfRangeException(
                    nameof(status))
            };
        }
    }
}
