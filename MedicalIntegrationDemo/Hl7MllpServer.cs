using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MedicalIntegrationDemo
{
    public class Hl7MllpServer(IOptions<Hl7ServerOptions> options, Hl7MessageProcessor processor) : BackgroundService
    {

        private readonly Hl7ServerOptions _options = options.Value;
        private readonly Hl7MessageProcessor _processor = processor;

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

                    await HandleClientAsync(client, stoppingToken);


                    //using var stream = client.GetStream();
                    //using var buffer = new MemoryStream();

                    //bool started = false;

                    //while (!stoppingToken.IsCancellationRequested)
                    //{
                    //    int value = stream.ReadByte();

                    //    if (value == -1)
                    //        break;

                    //    // Would this byte indicate the start of a new HL7 message? If so,
                    //    // we should reset the buffer and start collecting data.
                    //    if (value == 0x0B)
                    //    {
                    //        started = true;
                    //        buffer.SetLength(0);
                    //        continue;
                    //    }

                    //    // If there's no starting point, we should ignore the data until we receive a start byte
                    //    if (!started)
                    //        continue;

                    //    if (value == 0x1C)
                    //    {
                    //        // Read the next byte to ensure it's the correct terminator for MLLP
                    //        int terminator = stream.ReadByte();
                    //        if (terminator != 0x0D)
                    //            throw new InvalidDataException("Invalid MLLP terminator.");
                    //        string hl7 = Encoding.UTF8.GetString(buffer.ToArray());
                    //        Console.WriteLine();
                    //        Console.WriteLine("=== HL7 RECEIVED ===");
                    //        Console.WriteLine(hl7.Replace("\r", Environment.NewLine));

                    //        // Process the incoming message and generate an ACK
                    //        string ack = _processor.Process(hl7);

                    //        // Encode the ACK as an MLLP frame
                    //        byte[] ackPayload = Encoding.UTF8.GetBytes(ack);

                    //        // Prepare the MLLP frame with the size of payload + 3 bytes for the start and end delimiters
                    //        byte[] ackFrame = new byte[ackPayload.Length + 3];

                    //        // Add a start delimiter
                    //        ackFrame[0] = 0x0B;

                    //        // Copy the bytes from the pauload into the frame, starting at index 1 (the 0 index has the start delimiter)
                    //        Array.Copy(ackPayload, 0, ackFrame, 1, ackPayload.Length);

                    //        // Finalize the MLLP frame with the end delimiters
                    //        ackFrame[^2] = 0x1C;
                    //        ackFrame[^1] = 0x0D;


                    //        // Log the outgoing ACK and MLLP frame boundaries
                    //        Console.WriteLine("=== OUTGOING ACK ===");
                    //        Console.WriteLine(ack.Replace("\r", Environment.NewLine));

                    //        Console.WriteLine($"Frame length: {ackFrame.Length}");
                    //        Console.WriteLine($"First byte: 0x{ackFrame[0]:X2}");
                    //        Console.WriteLine($"Last two bytes: 0x{ackFrame[^2]:X2} 0x{ackFrame[^1]:X2}");

                    //        // Send the ACK through the same TCP connection
                    //        await stream.WriteAsync(ackFrame, stoppingToken);
                    //        await stream.FlushAsync(stoppingToken);

                    //        Console.WriteLine("HL7 ACK (Acknowledgment) sent.");

                    //        // Since the measage is terminated and processed, we can break out of
                    //        // the inner loop to wait for the next message.
                    //        break;
                    //    }

                    //    // If we reach here, it means we're in the middle of reading an HL7 message,
                    //    // so we should add the byte to our buffer
                    //    buffer.WriteByte((byte)value);
                    //}
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown, no action needed
            }
            catch (Exception ex)
            {
                // Send the exception to the console for debugging purposes
                // In a production environment, you might want to have a logger and log this exception
                // instead of writing it to the console.
                Console.WriteLine("An error occurred while processing HL7 messages.");
                Console.WriteLine(ex.Message);
            }
            finally
            {
                // Stop the listener when the service is stopping
                listener.Stop();
                Console.WriteLine("HL7 MLLP server stopped.");
            }
        }


        private async Task HandleClientAsync(TcpClient? client, CancellationToken stoppingToken)
        {
            ArgumentNullException.ThrowIfNull(client);

            using var stream = client.GetStream();
            using var buffer = new MemoryStream();

            bool started = false;
            byte[] oneByte = new byte[1];

            while (!stoppingToken.IsCancellationRequested)
            {
                int bytesRead = await stream.ReadAsync(oneByte.AsMemory(0, 1), stoppingToken);

                if (bytesRead == 0)
                    break;

                int value = oneByte[0];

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

                    // Read and validate the MLLP terminator asynchronously
                    int terminatorRead = await stream.ReadAsync(oneByte.AsMemory(0, 1), stoppingToken);

                    if (terminatorRead == 0 || oneByte[0] != 0x0D)
                    {
                        throw new InvalidDataException("Invalid MLLP terminator.");
                    }

                    string hl7 = Encoding.UTF8.GetString(buffer.ToArray());
                    Console.WriteLine();
                    Console.WriteLine("=== HL7 RECEIVED ===");
                    Console.WriteLine(hl7.Replace("\r", Environment.NewLine));

                    // Process the incoming message and generate an ACK
                    string ack = _processor.Process(hl7);

                    // Encode the ACK as an MLLP frame
                    byte[] ackPayload = Encoding.UTF8.GetBytes(ack);

                    // Prepare the MLLP frame with the size of payload + 3 bytes for the start and end delimiters
                    byte[] ackFrame = new byte[ackPayload.Length + 3];

                    // Add a start delimiter
                    ackFrame[0] = 0x0B;

                    // Copy the bytes from the pauload into the frame, starting at index 1 (the 0 index has the start delimiter)
                    Array.Copy(ackPayload, 0, ackFrame, 1, ackPayload.Length);

                    // Finalize the MLLP frame with the end delimiters
                    ackFrame[^2] = 0x1C;
                    ackFrame[^1] = 0x0D;


                    // Log the outgoing ACK and MLLP frame boundaries
                    Console.WriteLine("=== OUTGOING ACK ===");
                    Console.WriteLine(ack.Replace("\r", Environment.NewLine));

                    Console.WriteLine($"Frame length: {ackFrame.Length}");
                    Console.WriteLine($"First byte: 0x{ackFrame[0]:X2}");
                    Console.WriteLine($"Last two bytes: 0x{ackFrame[^2]:X2} 0x{ackFrame[^1]:X2}");

                    // Send the ACK through the same TCP connection
                    await stream.WriteAsync(ackFrame, stoppingToken);

                    Console.WriteLine("HL7 ACK (Acknowledgment) sent.");

                    // Since the measage is terminated and processed, we can break out of
                    // the inner loop to wait for the next message.
                    break;
                }

                // If we reach here, it means we're in the middle of reading an HL7 message,
                // so we should add the byte to our buffer
                buffer.WriteByte((byte)value);
            }
        }

    }
}