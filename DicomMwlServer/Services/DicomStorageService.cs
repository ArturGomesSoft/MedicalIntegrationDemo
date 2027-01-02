using System;
using System.Collections.Generic;
using System.Text;
using FellowOakDicom;
using Microsoft.Extensions.Options;

namespace DicomMwlServer.Services
{
    public class DicomStorageService(IOptions<DicomStorageOptions> options)
    {
        private readonly DicomStorageOptions _options = options.Value;

        public async Task<string> SaveAsync(DicomFile dicomFile, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dicomFile);

            var dataset = dicomFile.Dataset;

            // Extract the DICOM identifiers
            string studyUid = dataset.GetSingleValue<string>(DicomTag.StudyInstanceUID);
            string seriesUid = dataset.GetSingleValue<string>(DicomTag.SeriesInstanceUID);
            string instanceUid = dataset.GetSingleValue<string>(DicomTag.SOPInstanceUID);

            // Validate UIDs before using them in file paths
            ValidateUid(studyUid);
            ValidateUid(seriesUid);
            ValidateUid(instanceUid);

            // Build the storage directory hierarchy
            string directory = Path.Combine(_options.RootPath, "studies", studyUid, seriesUid);
            Directory.CreateDirectory(directory);

            string filePath = Path.Combine(directory, $"{instanceUid}.dcm");

            // Reject duplicate SOP Instance UIDs in this location
            if (File.Exists(filePath))
            {
                throw new IOException($"DICOM instance already exists: {instanceUid}");
            }

            // Save the DICOM instance
            await dicomFile.SaveAsync(filePath);

            return filePath;
        }

        private static void ValidateUid(string uid)
        {
            // DICOM UIDs contain only digits and dots
            if (string.IsNullOrWhiteSpace(uid) || uid.Length > 64 || uid.Any(c => !char.IsAsciiDigit(c) && c != '.'))
            {
                throw new InvalidDataException($"Invalid DICOM UID: {uid}");
            }
        }

    }
}
