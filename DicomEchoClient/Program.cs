using FellowOakDicom;
using FellowOakDicom.Network;
using FellowOakDicom.Network.Client;

namespace DicomEchoClient
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            // Initialize fo-dicom services
            new DicomSetupBuilder()
                .RegisterServices(services => services.AddFellowOakDicom())
                .Build();

            // Create a DICOM client
            var client = DicomClientFactory.Create(
                "127.0.0.1",
                11112,
                false,
                "CT_ROOM_1",
                "MWL_SCP");

            // Create a C-ECHO request
            var echoRequest = new DicomCEchoRequest();

            echoRequest.OnResponseReceived += (req, response) =>
            {
                Console.WriteLine($"C-ECHO response: {response.Status}");
            };

            await client.AddRequestAsync(echoRequest);

            // Create a worklist query for CT examinations
            var findRequest = DicomCFindRequest.CreateWorklistQuery(modality: "CT");

            // Get the scheduled procedure step from the query
            var scheduledStep = findRequest.Dataset.GetSequence(DicomTag.ScheduledProcedureStepSequence).Items[0];

            // Request examinations scheduled for December 24, 2026
            scheduledStep.AddOrUpdate(DicomTag.ScheduledProcedureStepStartDate, "20261224");


            findRequest.OnResponseReceived += (req, response) =>
            {
                Console.WriteLine($"C-FIND response: {response.Status}");

                if (response.Status == DicomStatus.Pending &&
                    response.Dataset != null)
                {
                    var dataset = response.Dataset;

                    Console.WriteLine($"Patient: {dataset.GetSingleValueOrDefault(DicomTag.PatientName, string.Empty)}");

                    Console.WriteLine($"Patient ID: {dataset.GetSingleValueOrDefault(DicomTag.PatientID, string.Empty)}");

                    Console.WriteLine($"Accession Number: {dataset.GetSingleValueOrDefault(DicomTag.AccessionNumber, string.Empty)}");

                    var sequence = dataset.GetSequence(DicomTag.ScheduledProcedureStepSequence);

                    if (sequence.Items.Count > 0)
                    {
                        var step = sequence.Items[0];

                        Console.WriteLine($"Modality: {step.GetSingleValueOrDefault(DicomTag.Modality, string.Empty)}");

                        Console.WriteLine($"Procedure: {step.GetSingleValueOrDefault(DicomTag.ScheduledProcedureStepDescription, string.Empty)}");
                    }
                }
            };

            await client.AddRequestAsync(findRequest);

            // Send both requests
            await client.SendAsync();


            // Create a unique MPPS SOP Instance UID
            var mppsUid = DicomUID.Generate();

            // Create an MPPS N-CREATE request
            var nCreateRequest = new DicomNCreateRequest(
                DicomUID.ModalityPerformedProcedureStep,
                mppsUid)
            {
                Dataset = CreateMppsDataset()
            };

            // Handle the MPPS response
            nCreateRequest.OnResponseReceived += (req, response) =>
            {
                Console.WriteLine($"MPPS N-CREATE response: {response.Status}");
            };

            // Create a separate DICOM association for MPPS
            var mppsClient = DicomClientFactory.Create(
                "127.0.0.1",
                11112,
                false,
                "CT_ROOM_1",
                "MWL_SCP");

            // Send the MPPS request
            await mppsClient.AddRequestAsync(nCreateRequest);
            await mppsClient.SendAsync();


            //******************

            // Create an N-SET request for the same MPPS instance
            var nSetRequest = new DicomNSetRequest(
                DicomUID.ModalityPerformedProcedureStep,
                mppsUid)
            {
                Dataset = new DicomDataset
                {
                    { DicomTag.PerformedProcedureStepStatus, "COMPLETED" },
                    { DicomTag.PerformedProcedureStepEndDate, DateTime.UtcNow.ToString("yyyyMMdd") },
                    { DicomTag.PerformedProcedureStepEndTime, DateTime.UtcNow.ToString("HHmmss") }
                }
            };

            // Handle the N-SET response
            nSetRequest.OnResponseReceived += (req, response) =>
            {
                Console.WriteLine($"MPPS N-SET response: {response.Status}");
            };

            // Create a new DICOM association for N-SET
            var nSetClient = DicomClientFactory.Create(
                "127.0.0.1",
                11112,
                false,
                "CT_ROOM_1",
                "MWL_SCP");

            // Send the N-SET request
            await nSetClient.AddRequestAsync(nSetRequest);
            await nSetClient.SendAsync();

            //******************

            // Load an existing DICOM test file
            //string dicomFilePath = @"D:\Development\MedicalIntegrationDemo\DicomStorage\studies\2.25.228939901328570022615937909011019530430\2.25.37180157940509865677214852935261302513\2.25.71530944196554384227576381789140158211.dcm";
            string dicomFilePath = @"D:\Development\MedicalIntegrationDemo\DicomStorage\DicomTestFiles\2.25.71530944196554384227576381789140158211.dcm";
            // Open a DICOM file
            var dicomFile = await DicomFile.OpenAsync(dicomFilePath);
            // Create a C-STORE request
            var storeRequest = new DicomCStoreRequest(dicomFile);

            storeRequest.OnResponseReceived += (req, response) =>
            {
                Console.WriteLine($"C-STORE response: {response.Status}");
            };

            // Create a separate DICOM client for C-STORE
            var storeClient = DicomClientFactory.Create(
                "127.0.0.1",
                11112,
                false,
                "CT_ROOM_1",
                "MWL_SCP");

            // Send the DICOM instance
            await storeClient.AddRequestAsync(storeRequest);
            await storeClient.SendAsync();


            Console.WriteLine("DICOM tests completed.");
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }

        private static DicomDataset CreateMppsDataset()
        {
            // Identify the scheduled procedure selected from the worklist
            var scheduledStep = new DicomDataset
            {
                { DicomTag.StudyInstanceUID, DicomUID.Generate().UID },
                { DicomTag.AccessionNumber, "ACC000459" },
                { DicomTag.RequestedProcedureID, "ORD000459" },
                { DicomTag.ScheduledProcedureStepID, "SPS000459" }
            };

            // Create the MPPS dataset
            var dataset = new DicomDataset
            {
                { DicomTag.PerformedStationAETitle, "CT_ROOM_1" },
                { DicomTag.PerformedProcedureStepStartDate, "20261226" },
                { DicomTag.PerformedProcedureStepStartTime, "100000" },
                { DicomTag.PerformedProcedureStepStatus, "IN PROGRESS" },
                { DicomTag.PerformedProcedureStepID, "PPS000459" }
            };

            // Link the performed procedure to the scheduled procedure
            dataset.Add(new DicomSequence(
                DicomTag.ScheduledStepAttributesSequence,
                scheduledStep));

            return dataset;
        }

    }
}
