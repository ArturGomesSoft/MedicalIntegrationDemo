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

            Console.WriteLine("DICOM tests completed.");
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}
