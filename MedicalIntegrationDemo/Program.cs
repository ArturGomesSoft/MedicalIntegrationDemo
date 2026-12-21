using NHapi.Base.Parser;
using NHapi.Model.V25.Message;
using NHapi.Base;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MedicalIntegrationDemo.Data;
using Microsoft.EntityFrameworkCore;

namespace MedicalIntegrationDemo
{
    public class Program
    {
        static async Task Main(string[] args)
        {

            var builder = Host.CreateApplicationBuilder(args);

            builder.Services
                .AddOptions<Hl7ServerOptions>()
                .Bind(builder.Configuration.GetSection(Hl7ServerOptions.SectionName))
                .Validate(o => o.Port is >= 1 and <= 65535, "Port must be between 1 and 65535")
                .Validate(o => System.Net.IPAddress.TryParse(o.Host, out _), "Host must be a valid IP address")
                .ValidateOnStart();

            builder.Services.AddHostedService<Hl7MllpServer>();

            builder.Services.AddSingleton<Hl7MessageProcessor>();

            // Register the RIS database context
            builder.Services.AddDbContext<RisDbContext>(options =>
                options.UseSqlite(builder.Configuration.GetConnectionString("RisDatabase")));

            var app = builder.Build();
            await app.RunAsync();

        }
    }

    /*
    public class FirstMessageParserExample
    {
        static void Main(string[] args)
        {

            string hl7 = """
MSH|^~\&|HIS|HOSPITAL|RIS|RADIOLOGIA|20261221143000||ORM^O01|MSG000123|P|2.5
PID|1||123456^^^HOSPITAL^MR||SILVA^JOAO||19800115|M
PV1|1|O|RADIOLOGIA
ORC|NW|ORD000456
OBR|1|ORD000456||CTCHEST^TAC Torax^L
""";

            // HL7 uses \r to separate segments
            hl7 = hl7.Replace("\r\n", "\r").Replace("\n", "\r");

            // Create the parser
            var parser = new PipeParser();

            // Parse the message
            var message = parser.Parse(hl7);

            // Convert to ORM_O01 structure
            var orderMessage = (ORM_O01)message;

            // Extract the patient
            var patient = orderMessage.PATIENT.PID;

            string patientId = patient.GetPatientIdentifierList(0).IDNumber.Value;
            string lastName = patient.GetPatientName(0).FamilyName.Surname.Value;
            string firstName = patient.GetPatientName(0).GivenName.Value;

            // Extract the order
            var order = orderMessage.GetORDER(0);

            string orderId = order.ORC.PlacerOrderNumber.EntityIdentifier.Value;
            string orderControl = order.ORC.OrderControl.Value;

            string examCode = order.ORDER_DETAIL.OBR.UniversalServiceIdentifier.Identifier.Value;
            string examDescription =
                order.ORDER_DETAIL.OBR.UniversalServiceIdentifier.Text.Value;

            // Display results
            Console.WriteLine("=== HL7 ORM^O01 ===");
            Console.WriteLine($"Patient: {firstName} {lastName}");
            Console.WriteLine($"Patient ID: {patientId}");
            Console.WriteLine($"Order: {orderId}");
            Console.WriteLine($"Operation: {orderControl}");
            Console.WriteLine($"Exame: {examCode} - {examDescription}");

            // Identificador da mensagem original (MSH-10)
            string messageId = orderMessage.MSH.MessageControlID.Value;

            // Construir a mensagem ACK
            // Gerar identificador curto (20 caracteres)
            string ackId = $"ACK{Guid.NewGuid():N}"[..20];
            string ackText =
                $"MSH|^~\\&|RIS|RADIOLOGIA|HIS|HOSPITAL|" +
                $"{DateTime.Now:yyyyMMddHHmmss}||ACK^O01|" +
                $"{ackId}|P|2.5\r" +
                $"MSA|AA|{messageId}\r";

            // Mostrar o ACK
            Console.WriteLine();
            Console.WriteLine("=== ACK HL7 ===");
            Console.WriteLine(ackText.Replace("\r", Environment.NewLine));

        }
    }
    */
}
