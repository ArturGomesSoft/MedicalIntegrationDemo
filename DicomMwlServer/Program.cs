using DicomMwlServer.Services;
using FellowOakDicom;
using MedicalIntegrationDemo.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DicomMwlServer
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);

            // Register fo-dicom services
            builder.Services.AddFellowOakDicom();

            // Register the RIS database context factory
            var connectionString = builder.Configuration.GetConnectionString("RisDatabase") 
                ?? throw new InvalidOperationException("RIS database connection string is missing.");
            builder.Services.AddDbContextFactory<RisDbContext>(options => options.UseSqlite(connectionString));

            // Bind and validate server configuration
            builder.Services
                .AddOptions<DicomServerOptions>()
                .Bind(builder.Configuration.GetSection(DicomServerOptions.SectionName))
                .Validate(o => o.Port is >= 1 and <= 65535, "DICOM port must be between 1 and 65535.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.AeTitle) && o.AeTitle.Length <= 16, "DICOM AE Title must contain between 1 and 16 characters.")
                .ValidateOnStart();

            builder.Services.AddHostedService<DicomServerWorker>();

            builder.Services.AddSingleton<MppsPersistenceService>();

            builder.Services.AddSingleton<DicomStorageService>();

            builder.Services
                .AddOptions<DicomStorageOptions>()
                .Bind(builder.Configuration.GetSection(DicomStorageOptions.SectionName))
                .Validate(o => !string.IsNullOrWhiteSpace(o.RootPath) && Path.IsPathFullyQualified(o.RootPath), "DICOM storage path must be absolute")
                .Validate(o => o.MaxInstanceSizeMB is >= 1 and <= 2048, "Maximum DICOM instance size must be between 1 and 2048 MB.")
                .ValidateOnStart();

            using var host = builder.Build();

            // Initialize fo-dicom with the application's DI container
            DicomSetupBuilder.UseServiceProvider(host.Services);


            await host.RunAsync();
        }
        
    }
}
