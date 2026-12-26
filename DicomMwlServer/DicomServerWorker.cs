using FellowOakDicom.Network;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DicomMwlServer
{
    public sealed class DicomServerWorker : IHostedService
    {
        private readonly IDicomServerFactory _serverFactory;
        private readonly DicomServerOptions _options;
        private readonly ILogger<DicomServerWorker> _logger;
        private IDicomServer? _server;

        public DicomServerWorker(IDicomServerFactory serverFactory,
                                 IOptions<DicomServerOptions> options,
                                 ILogger<DicomServerWorker> logger)
        {
            _serverFactory = serverFactory;
            _options = options.Value;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            // Start the DICOM verification server
            _server = _serverFactory.Create<DicomServiceProvider>(_options.Port);

            _logger.LogInformation("DICOM C-ECHO server started on port {Port}", _options.Port);

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            // Stop accepting DICOM associations
            _server?.Stop();

            _logger.LogInformation("DICOM server stopped.");

            return Task.CompletedTask;
        }
    }
}
