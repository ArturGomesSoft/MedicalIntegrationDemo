using FellowOakDicom;
using FellowOakDicom.Network;
using Microsoft.Extensions.Logging;
using System.Text;
using MedicalIntegrationDemo.Data;
using Microsoft.EntityFrameworkCore;

namespace DicomMwlServer
{
    public class DicomEchoService : DicomService, IDicomServiceProvider, IDicomCEchoProvider, IDicomCFindProvider
    {
        private readonly IDbContextFactory<RisDbContext> _dbContextFactory;

        public DicomEchoService(INetworkStream stream,
                                Encoding fallbackEncoding,
                                ILogger logger,
                                DicomServiceDependencies dependencies,
                                IDbContextFactory<RisDbContext> dbContextFactory)
            : base(stream, fallbackEncoding, logger, dependencies)
        {
            _dbContextFactory = dbContextFactory;
        }

        public Task OnReceiveAssociationRequestAsync(DicomAssociation association)
        {
            // Accept verification and modality worklist presentation contexts
            foreach (var context in association.PresentationContexts)
            {
                if (context.AbstractSyntax == DicomUID.Verification ||
                    context.AbstractSyntax == DicomUID.ModalityWorklistInformationModelFind)
                {
                    context.AcceptTransferSyntaxes(DicomTransferSyntax.ExplicitVRLittleEndian, DicomTransferSyntax.ImplicitVRLittleEndian);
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

        public async IAsyncEnumerable<DicomCFindResponse> OnCFindRequestAsync(DicomCFindRequest request)
        {

            // Read the requested modality from the C-FIND query
            string requestedModality = string.Empty;

            if (request.Dataset.TryGetSequence(DicomTag.ScheduledProcedureStepSequence, out var sequence) && sequence.Items.Count > 0)
            {
                requestedModality = sequence.Items[0].GetSingleValueOrDefault(DicomTag.Modality, string.Empty);
            }

            Console.WriteLine($"Requested modality: {requestedModality}");


            // Create a database context for this C-FIND operation
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

            // Load scheduled imaging orders and their patients
            var query = dbContext.ImagingOrders
                .Include(o => o.Patient)
                .AsNoTracking()
                .Where(o =>
                    o.ScheduledDateTime != null &&
                    o.Modality != null &&
                    o.ScheduledProcedureStepId != null);

            // Aply the requested modality filter when provided
            if (!string.IsNullOrWhiteSpace(requestedModality))
            {
                query = query.Where(o => o.Modality == requestedModality);
            }

            // Ececute the filtered query
            var orders = await query.ToListAsync();
            Console.WriteLine($"Matching RIS orders: {orders.Count}");

            foreach (var order in orders)
            {
                var patient = order.Patient;

                // Create the scheduled procedure step
                var scheduledStep = new DicomDataset
                {
                    { DicomTag.ScheduledStationAETitle, "CT_ROOM_1" },
                    { DicomTag.ScheduledProcedureStepStartDate, order.ScheduledDateTime!.Value.ToString("yyyyMMdd") },
                    { DicomTag.ScheduledProcedureStepStartTime, order.ScheduledDateTime!.Value.ToString("HHmmss") },
                    { DicomTag.Modality, order.Modality! },
                    { DicomTag.ScheduledProcedureStepID, order.ScheduledProcedureStepId! },
                    { DicomTag.ScheduledProcedureStepDescription, order.ProcedureDescription }
                };

                // Create the worklist item
                var worklistItem = new DicomDataset
                {
                    { DicomTag.PatientName, $"{patient.LastName}^{patient.FirstName}" },
                    { DicomTag.PatientID, patient.PatientIdentifier },
                    { DicomTag.AccessionNumber, order.AccessionNumber ?? string.Empty },
                    { DicomTag.RequestedProcedureDescription, order.ProcedureDescription },
                    { DicomTag.RequestedProcedureID, order.PlacerOrderNumber }
                };

                if (patient.DateOfBirth.HasValue)
                {
                    worklistItem.Add(DicomTag.PatientBirthDate, patient.DateOfBirth.Value.ToString("yyyyMMdd"));
                }

                if (!string.IsNullOrWhiteSpace(patient.Sex))
                {
                    worklistItem.Add(DicomTag.PatientSex, patient.Sex);
                }

                // Add the scheduled procedure step sequence
                worklistItem.Add(new DicomSequence(DicomTag.ScheduledProcedureStepSequence, scheduledStep));

                // Return one response per scheduled examination
                yield return new DicomCFindResponse(request, DicomStatus.Pending)
                {
                    Dataset = worklistItem
                };
            }

            // Indicate that the C-FIND operation has finished
            yield return new DicomCFindResponse(request, DicomStatus.Success);
        }
    }
}
