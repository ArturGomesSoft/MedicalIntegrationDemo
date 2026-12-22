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
            var request = new DicomCEchoRequest();

            request.OnResponseReceived += (req, response) =>
            {
                Console.WriteLine($"C-ECHO response: {response.Status}");
            };

            // Send the verification request
            await client.AddRequestAsync(request);
            await client.SendAsync();

            Console.WriteLine("C-ECHO test completed.");

            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}
