using Microsoft.Extensions.Options;
using System.Net.Sockets;
using System.Text;

namespace Hl7ClientDemo
{
    public class Hl7MllpClient
    {
        private readonly Hl7ClientOptions _options;

        public Hl7MllpClient(IOptions<Hl7ClientOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendAsync(string hl7, CancellationToken cancellationToken = default)
        {
            // Normalize HL7 separators
            hl7 = hl7.Replace("\r\n", "\r")
                     .Replace("\n", "\r")
                     .TrimEnd('\r') + "\r";

            byte[] payload = Encoding.UTF8.GetBytes(hl7);

            // Build MLLP frame
            byte[] message = new byte[payload.Length + 3];

            message[0] = 0x0B;

            Array.Copy(payload, 0, message, 1, payload.Length);

            message[^2] = 0x1C;
            message[^1] = 0x0D;

            // Establish TCP connection
            using var client = new TcpClient();

            await client.ConnectAsync(
                _options.Host,
                _options.Port,
                cancellationToken);

            using var stream = client.GetStream();

            await stream.WriteAsync(message, cancellationToken);

            Console.WriteLine( $"HL7 message sent to {_options.Host}:{_options.Port}");


        }
    }
}
