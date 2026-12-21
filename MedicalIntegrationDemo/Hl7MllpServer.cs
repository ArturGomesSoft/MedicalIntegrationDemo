using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MedicalIntegrationDemo
{
    public class Hl7MllpServer : BackgroundService
    {

        private readonly Hl7ServerOptions _options;

        public Hl7MllpServer(IOptions<Hl7ServerOptions> options)
        {
            _options = options.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var address = IPAddress.Parse(_options.Host);

            // Create a TCP listener to listen for incoming HL7 messages
            var listener = new TcpListener(address, _options.Port);

            listener.Start();

            Console.WriteLine($"HL7 MLLP server started on port {listener.LocalEndpoint}...");

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    using var client = await listener.AcceptTcpClientAsync(stoppingToken);

                    using var stream = client.GetStream();
                    using var buffer = new MemoryStream();

                    bool started = false;

                    while (!stoppingToken.IsCancellationRequested)
                    {
                        int value = stream.ReadByte();

                        if (value == -1)
                            break;

                        // Would this byte indicate the start of a new HL7 message? If so,
                        // we should reset the buffer and start collecting data.
                        if (value == 0x0B)
                        {
                            started = true;
                            buffer.SetLength(0);
                            continue;
                        }

                        // If there's no starting point, we should ignore the data until we receive a start byte
                        if (!started)
                            continue;

                        if (value == 0x1C)
                        {
                            // Read the next byte to ensure it's the correct terminator for MLLP
                            int terminator = stream.ReadByte();
                            if (terminator != 0x0D)
                                throw new InvalidDataException("Terminador MLLP inválido.");
                            string hl7 = Encoding.UTF8.GetString(buffer.ToArray());
                            Console.WriteLine();
                            Console.WriteLine("=== HL7 RECEBIDO ===");
                            Console.WriteLine(hl7.Replace("\r", Environment.NewLine));
                            break;
                        }

                        // If we reach here, it means we're in the middle of reading an HL7 message,
                        // so we should add the byte to our buffer
                        buffer.WriteByte((byte)value);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown, no action needed
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                listener.Stop();
            }
        }
    }
}