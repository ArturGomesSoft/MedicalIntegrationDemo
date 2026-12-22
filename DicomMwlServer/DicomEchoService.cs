using FellowOakDicom;
using FellowOakDicom.Network;
using Microsoft.Extensions.Logging;
using System.Text;

namespace DicomMwlServer
{
    public class DicomEchoService : DicomService, IDicomServiceProvider, IDicomCEchoProvider
    {
        public DicomEchoService(INetworkStream stream,
                                Encoding fallbackEncoding,
                                ILogger logger,
                                DicomServiceDependencies dependencies)
            : base(stream, fallbackEncoding, logger, dependencies)
        {
        }

        public Task OnReceiveAssociationRequestAsync(DicomAssociation association)
        {
            // Accept the verification presentation context
            foreach (var context in association.PresentationContexts)
            {
                if (context.AbstractSyntax == DicomUID.Verification)
                {
                    context.AcceptTransferSyntaxes(DicomTransferSyntax.ExplicitVRLittleEndian,
                                                   DicomTransferSyntax.ImplicitVRLittleEndian);
                }
            }

            return SendAssociationAcceptAsync(association);
        }

        public Task OnReceiveAssociationReleaseRequestAsync()
        {
            return SendAssociationReleaseResponseAsync();
        }

        public void OnReceiveAbort(DicomAbortSource source, DicomAbortReason reason)
        {
            Logger.LogWarning("DICOM association aborted: {Reason}", reason);
        }

        public void OnConnectionClosed(Exception exception)
        {
            // Connection cleanup is handled by fo-dicom
        }

        public Task<DicomCEchoResponse> OnCEchoRequestAsync(DicomCEchoRequest request)
        {
            Logger.LogInformation("DICOM C-ECHO request received.");

            return Task.FromResult(new DicomCEchoResponse(request, DicomStatus.Success));
        }
    }
}
