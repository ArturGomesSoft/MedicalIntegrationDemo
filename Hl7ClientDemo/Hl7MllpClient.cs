using Microsoft.Extensions.Options;
using NHapi.Base.Parser;
using NHapi.Model.V25.Message;
using System.Net.Sockets;
using System.Text;

namespace Hl7ClientDemo
{
    public class Hl7MllpClient(IOptions<Hl7ClientOptions> options, Hl7AckValidator ackValidator)
    {
        private readonly Hl7ClientOptions _options = options.Value;
        private readonly Hl7AckValidator _ackValidator = ackValidator;

        public async Task SendAsync(string hl7, CancellationToken cancellationToken = default)
        {
            // Extract the original message control ID from the HL7 message to validate the ACK later
            var parser = new PipeParser();
            string normalizedHl7 = hl7.Replace("\r\n", "\r").Replace("\n", "\r");
            var originalMessage = (ORM_O01)parser.Parse(normalizedHl7);
            var originalMessageId = originalMessage.MSH.MessageControlID.Value;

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

            await client.ConnectAsync(_options.Host, _options.Port, cancellationToken);

            using var stream = client.GetStream();

            // Send the message over the TCP stream
            await stream.WriteAsync(message, cancellationToken);
            //await stream.FlushAsync(cancellationToken);  // Flush is not strictly necessary here, as WriteAsync should send the data immediately.
            Console.WriteLine($"HL7 message sent to {_options.Host}:{_options.Port}");

            // Receive the ACK with timeout and message size validation
            string ack = await ReadAckAsync(stream, cancellationToken);

            // Validate the ACK against the original message
            _ackValidator.Validate(ack, originalMessageId);

            Console.WriteLine();
            Console.WriteLine("=== HL7 ACK RECEIVED ===");
            Console.WriteLine(ack.Replace("\r", Environment.NewLine));

            Console.ReadKey();

        }

        private async Task<string> ReadAckAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            timeoutCts.CancelAfter(TimeSpan.FromSeconds(_options.AckTimeoutSeconds));

            using var buffer = new MemoryStream();

            byte[] oneByte = new byte[1];
            bool started = false;

            while (true)
            {
                int count;

                try
                {
                    count = await stream.ReadAsync(oneByte.AsMemory(0, 1), timeoutCts.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    throw new TimeoutException("Timed out waiting for the HL7 ACK.");
                }

                if (count == 0)
                {
                    throw new IOException("Connection closed before receiving the ACK.");
                }

                byte value = oneByte[0];

                // If it was not yet "started", let's check the first byte to see if it's the MLLP start byte (0x0B).
                // If it is, we can start reading the ACK. If not, we throw an exception.
                if (!started)
                {
                    if (value != 0x0B)
                    {
                        throw new InvalidDataException("Invalid MLLP start byte.");
                    }

                    started = true;
                    continue;
                }

                if (value == 0x1C)
                {
                    // We've reached the end of the ACK message.
                    // Now we need to read the terminator byte (0x0D) and validate it.
                    int terminatorCount = await stream.ReadAsync(oneByte.AsMemory(0, 1), timeoutCts.Token);

                    if (terminatorCount == 0 || oneByte[0] != 0x0D)
                    {
                        throw new InvalidDataException("Invalid MLLP terminator.");
                    }

                    break;
                }

                if (buffer.Length >= _options.MaxAckSizeBytes)
                {
                    throw new InvalidDataException("HL7 ACK exceeds the maximum allowed size.");
                }

                buffer.WriteByte(value);
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
        }
    }
}
