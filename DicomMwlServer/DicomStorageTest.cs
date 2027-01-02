using DicomMwlServer.Services;
using FellowOakDicom;
using System;
using System.Collections.Generic;
using System.Text;

namespace DicomMwlServer
{
    public static class DicomStorageTest
    {

        public static async Task RunAsync(DicomStorageService storageService)
        {
            // Create a synthetic DICOM dataset
            var dataset = new DicomDataset
            {
                { DicomTag.PatientName, "TEST^PATIENT" },
                { DicomTag.PatientID, "TEST001" },
                { DicomTag.StudyInstanceUID, DicomUID.Generate().UID },
                { DicomTag.SeriesInstanceUID, DicomUID.Generate().UID },
                { DicomTag.SOPInstanceUID, DicomUID.Generate().UID },
                { DicomTag.SOPClassUID, DicomUID.SecondaryCaptureImageStorage.UID },
                { DicomTag.Modality, "OT" }
            };

            // Create a DICOM file for testing storage
            var dicomFile = new DicomFile(dataset);

            // Save the DICOM file using our storage service
            string filePath = await storageService.SaveAsync(dicomFile);

            Console.WriteLine($"DICOM test file saved: {filePath}");
        }

    }
}
