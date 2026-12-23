using DicomMwlServer;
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
            var connectionString = builder.Configuration.GetConnectionString("RisDatabase") ?? throw new InvalidOperationException("RIS database connection string is missing.");

            builder.Services.AddDbContextFactory<RisDbContext>(options => options.UseSqlite(connectionString));


            // Bind and validate server configuration
            builder.Services
                .AddOptions<DicomServerOptions>()
                .Bind(builder.Configuration.GetSection(DicomServerOptions.SectionName))
                .Validate(o => o.Port is >= 1 and <= 65535, "DICOM port must be between 1 and 65535.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.AeTitle) && o.AeTitle.Length <= 16, "DICOM AE Title must contain between 1 and 16 characters.")
                .ValidateOnStart();

            builder.Services.AddHostedService<DicomServerWorker>();

            using var host = builder.Build();

            // Initialize fo-dicom with the application's DI container
            DicomSetupBuilder.UseServiceProvider(host.Services);

            await host.RunAsync();
        }


        //static void Main(string[] args)
        //{
        //    // Create a DICOM dataset with fictional patient data
        //    var dataset = new DicomDataset
        //    {
        //        { DicomTag.PatientName, "SILVA^JOAO" },
        //        { DicomTag.PatientID, "123456" },
        //        { DicomTag.PatientBirthDate, "19800115" },
        //        { DicomTag.PatientSex, "M" },
        //        { DicomTag.AccessionNumber, "ACC000459" },
        //        { DicomTag.Modality, "CT" },
        //        { DicomTag.StudyInstanceUID, DicomUID.Generate().UID }
        //    };

        //    // Create the scheduled procedure step dataset
        //    var scheduledProcedureStep = new DicomDataset
        //    {
        //        { DicomTag.ScheduledStationAETitle, "CT_ROOM_1" },
        //        { DicomTag.ScheduledProcedureStepStartDate, "20261223" },
        //        { DicomTag.ScheduledProcedureStepStartTime, "100000" },
        //        { DicomTag.Modality, "CT" },
        //        { DicomTag.ScheduledProcedureStepID, "SPS000459" },
        //        { DicomTag.ScheduledProcedureStepDescription, "CT Chest" }
        //    };

        //    // Add the scheduled procedure step sequence to the worklist dataset
        //    dataset.Add(
        //        new DicomSequence(
        //            DicomTag.ScheduledProcedureStepSequence,
        //            scheduledProcedureStep));

        //    // Read DICOM attributes
        //    string patientName = dataset.GetSingleValue<string>(DicomTag.PatientName);

        //    string patientId = dataset.GetSingleValue<string>(DicomTag.PatientID);

        //    string accessionNumber = dataset.GetSingleValue<string>(DicomTag.AccessionNumber);

        //    string modality = dataset.GetSingleValue<string>(DicomTag.Modality);

        //    string studyUid = dataset.GetSingleValue<string>(DicomTag.StudyInstanceUID);

        //    // Display the results
        //    Console.WriteLine("=== DICOM DATASET ===");
        //    Console.WriteLine($"Patient: {patientName}");
        //    Console.WriteLine($"Patient ID: {patientId}");
        //    Console.WriteLine($"Accession Number: {accessionNumber}");
        //    Console.WriteLine($"Modality: {modality}");
        //    Console.WriteLine($"Study Instance UID: {studyUid}");


        //    // Read the scheduled procedure step sequence
        //    var sequence = dataset.GetSequence(DicomTag.ScheduledProcedureStepSequence);

        //    var step = sequence.Items[0];

        //    string stationAeTitle = step.GetSingleValue<string>(DicomTag.ScheduledStationAETitle);

        //    string scheduledDate = step.GetSingleValue<string>(DicomTag.ScheduledProcedureStepStartDate);

        //    string scheduledTime = step.GetSingleValue<string>(DicomTag.ScheduledProcedureStepStartTime);

        //    string stepDescription = step.GetSingleValue<string>(DicomTag.ScheduledProcedureStepDescription);

        //    Console.WriteLine();
        //    Console.WriteLine("=== SCHEDULED PROCEDURE STEP ===");
        //    Console.WriteLine($"Station AE Title: {stationAeTitle}");
        //    Console.WriteLine($"Scheduled Date: {scheduledDate}");
        //    Console.WriteLine($"Scheduled Time: {scheduledTime}");
        //    Console.WriteLine($"Procedure: {stepDescription}");


        //    Console.ReadKey();

        //}
    }
}
