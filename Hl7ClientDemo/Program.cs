using Hl7ClientDemo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Hl7ClientDemo
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);

            // Register the configurations
            builder.Services
                .AddOptions<Hl7ClientOptions>()
                .Bind(builder.Configuration.GetSection(Hl7ClientOptions.SectionName))
                .Validate(o => !string.IsNullOrWhiteSpace(o.Host), "Host is required.")
                .Validate(o => o.Port is >= 1 and <= 65535, "Invalid TCP port.")
                .Validate(o => o.AckTimeoutSeconds is >= 1 and <= 300, "ACK timeout must be between 1 and 300 seconds.")
                .Validate(o => o.MaxAckSizeBytes is >= 1024 and <= 65536, "Maximum ACK size must be between 1 KB and 64 KB.")
                .ValidateOnStart();

            // Register the client
            builder.Services.AddTransient<Hl7MllpClient>();
            builder.Services.AddTransient<Hl7AckValidator>();


            using var host = builder.Build();
            await host.StartAsync();

            // Get the service through DI
            var client = host.Services.GetRequiredService<Hl7MllpClient>();

            // Message to be sent
            string hl7 = """
MSH|^~\&|HIS|HOSPITAL|RIS|RADIOLOGIA|20261221143000||ORM^O01|MSG000124|P|2.5
PID|1||123456^^^HOSPITAL^MR||SILVA^JOAO||19800115|M
PV1|1|O|RADIOLOGIA
ORC|NW|ORD000457
OBR|1|ORD000457||CTCHEST^TAC Torax^L
""";

            // Send the message
            await client.SendAsync(hl7);

            // Stop the host
            await host.StopAsync();
        }
    }
}
