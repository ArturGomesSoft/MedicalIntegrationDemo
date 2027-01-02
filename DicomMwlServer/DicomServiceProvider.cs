using DicomMwlServer.Services;
using FellowOakDicom;
using FellowOakDicom.Network;
using MedicalIntegrationDemo.Data;
using MedicalIntegrationDemo.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;

namespace DicomMwlServer
{
    public class DicomServiceProvider : DicomService, IDicomServiceProvider, IDicomCEchoProvider, IDicomCFindProvider, IDicomNServiceProvider, IDicomCStoreProvider
    {
        private readonly IDbContextFactory<RisDbContext> _dbContextFactory;
        private readonly MppsPersistenceService _mppsPersistenceService;
        private readonly DicomStorageService _dicomStorageService;

        public DicomServiceProvider(INetworkStream stream,
                                Encoding fallbackEncoding,
                                ILogger logger,
                                DicomServiceDependencies dependencies,
                                IDbContextFactory<RisDbContext> dbContextFactory,
                                MppsPersistenceService mppsPersistenceService,
                                DicomStorageService dicomStorageService
                                )
            : base(stream, fallbackEncoding, logger, dependencies)
        {
            _dbContextFactory = dbContextFactory;
            _mppsPersistenceService = mppsPersistenceService;
            _dicomStorageService = dicomStorageService;
        }


        // Supported transfer syntaxes for uncompressed DICOM images
        private static readonly DicomTransferSyntax[] StorageTransferSyntaxes =
        [
            DicomTransferSyntax.ExplicitVRLittleEndian,
            DicomTransferSyntax.ImplicitVRLittleEndian
        ];

        public Task OnReceiveAssociationRequestAsync(DicomAssociation association)
        {
            // Accept verification and modality worklist presentation contexts
            foreach (var context in association.PresentationContexts)
            {
                if (context.AbstractSyntax == DicomUID.Verification ||
                    context.AbstractSyntax == DicomUID.ModalityWorklistInformationModelFind ||
                    context.AbstractSyntax == DicomUID.ModalityPerformedProcedureStep)
                {
                    context.AcceptTransferSyntaxes(DicomTransferSyntax.ExplicitVRLittleEndian,
                                                   DicomTransferSyntax.ImplicitVRLittleEndian);
                }
                else if (context.AbstractSyntax == DicomUID.CTImageStorage ||
                         context.AbstractSyntax == DicomUID.MRImageStorage ||
                         context.AbstractSyntax == DicomUID.SecondaryCaptureImageStorage)
                {
                    // Accept selected image storage SOP Classes
                    context.AcceptTransferSyntaxes(StorageTransferSyntaxes);
                }
                else
                {
                    context.SetResult(DicomPresentationContextResult.RejectAbstractSyntaxNotSupported);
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

            // Read the requested modality and scheduled date
            string requestedModality = string.Empty;
            string requestedDate = string.Empty;

            if (request.Dataset.TryGetSequence(DicomTag.ScheduledProcedureStepSequence, out var sequence) && sequence.Items.Count > 0)
            {
                var step = sequence.Items[0];
                requestedModality = step.GetSingleValueOrDefault(DicomTag.Modality, string.Empty);
                requestedDate = step.GetSingleValueOrDefault(DicomTag.ScheduledProcedureStepStartDate, string.Empty);
            }

            Console.WriteLine($"Requested modality: {requestedModality}");
            Console.WriteLine($"Requested date: {requestedDate}");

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

            // Apply the scheduled date filter when provided
            if (!string.IsNullOrWhiteSpace(requestedDate))
            {
                if (DateTime.TryParseExact(requestedDate, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var scheduledDate))
                {
                    // We should get the items for the whole day, from 00:00:00 until 23:59:59
                    var nextDay = scheduledDate.AddDays(1);
                    query = query.Where(o =>
                        o.ScheduledDateTime >= scheduledDate &&
                        o.ScheduledDateTime < nextDay);
                }
            }

            // Execute the filtered query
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

        public Task<DicomNActionResponse> OnNActionRequestAsync(DicomNActionRequest request)
        {
            throw new NotImplementedException();
        }

        public async Task<DicomNCreateResponse> OnNCreateRequestAsync(DicomNCreateRequest request)
        {
            // Validate the requested SOP Class
            if (request.SOPClassUID != DicomUID.ModalityPerformedProcedureStep)
            {
                return new DicomNCreateResponse(
                    request,
                    DicomStatus.SOPClassNotSupported);
            }

            // Extract the MPPS SOP Instance UID
            string sopInstanceUid = request.SOPInstanceUID.UID;

            // Extract the MPPS attributes
            var dataset = request.Dataset;

            // Extract the scheduled procedure linked to this MPPS
            var scheduledSequence = dataset.GetSequence(DicomTag.ScheduledStepAttributesSequence);

            if (scheduledSequence.Items.Count == 0)
            {
                return new DicomNCreateResponse(
                    request,
                    DicomStatus.InvalidAttributeValue);
            }

            var scheduledStep = scheduledSequence.Items[0];

            string accessionNumber =
                scheduledStep.GetSingleValueOrDefault(
                    DicomTag.AccessionNumber,
                    string.Empty);

            string requestedProcedureId =
                scheduledStep.GetSingleValueOrDefault(
                    DicomTag.RequestedProcedureID,
                    string.Empty);

            string scheduledStepId =
                scheduledStep.GetSingleValueOrDefault(
                    DicomTag.ScheduledProcedureStepID,
                    string.Empty);

            // Log the scheduled procedure identification
            Logger.LogInformation(
                "MPPS linked to Accession: {Accession}, " +
                "Requested Procedure: {ProcedureId}, " +
                "Scheduled Step: {StepId}",
                accessionNumber,
                requestedProcedureId,
                scheduledStepId);

            string status = dataset.GetSingleValueOrDefault(
                DicomTag.PerformedProcedureStepStatus,
                string.Empty);

            string modalityAeTitle = dataset.GetSingleValueOrDefault(
                DicomTag.PerformedStationAETitle,
                string.Empty);

            string startDate = dataset.GetSingleValueOrDefault(
                DicomTag.PerformedProcedureStepStartDate,
                string.Empty);

            string startTime = dataset.GetSingleValueOrDefault(
                DicomTag.PerformedProcedureStepStartTime,
                string.Empty);

            // Log the received MPPS information
            Logger.LogInformation("MPPS N-CREATE received. UID: {Uid}, Status: {Status}, AE Title: {AeTitle}, Start: {Date} {Time}",
                                   sopInstanceUid, status, modalityAeTitle, startDate, startTime);

            // Validate the initial MPPS status
            if (status != "IN PROGRESS")
            {
                return new DicomNCreateResponse(
                    request,
                    DicomStatus.InvalidAttributeValue);
            }

            // Validate and parse the performed procedure start date and time
            if (!DateTime.TryParseExact(
                    startDate + startTime,
                    "yyyyMMddHHmmss",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out DateTime startedAt))
            {
                return new DicomNCreateResponse(
                    request,
                    DicomStatus.InvalidAttributeValue);
            }

            // Interpret the modality's local time as UTC for this demo
            DateTime startedAtUtc =
                DateTime.SpecifyKind(startedAt, DateTimeKind.Utc);

            // Persist the MPPS record
            bool created = await _mppsPersistenceService.CreateAsync(
                sopInstanceUid,
                accessionNumber,
                modalityAeTitle,
                startedAtUtc);

            if (!created)
            {
                Logger.LogWarning(
                    "MPPS could not be created for accession {Accession}",
                    accessionNumber);

                return new DicomNCreateResponse(
                    request,
                    DicomStatus.ProcessingFailure);
            }

            // Return success only after persistence
            return new DicomNCreateResponse(
                request,
                DicomStatus.Success);
        }

        public Task<DicomNDeleteResponse> OnNDeleteRequestAsync(DicomNDeleteRequest request)
        {
            throw new NotImplementedException();
        }

        public Task<DicomNEventReportResponse> OnNEventReportRequestAsync(DicomNEventReportRequest request)
        {
            throw new NotImplementedException();
        }

        public Task<DicomNGetResponse> OnNGetRequestAsync(DicomNGetRequest request)
        {
            throw new NotImplementedException();
        }

        public async Task<DicomNSetResponse> OnNSetRequestAsync(DicomNSetRequest request)
        {
            // Validate the MPPS SOP Class
            if (request.SOPClassUID != DicomUID.ModalityPerformedProcedureStep)
            {
                return new DicomNSetResponse(request, DicomStatus.SOPClassNotSupported);
            }

            // Identify the existing MPPS instance
            string sopInstanceUid = request.SOPInstanceUID.UID;

            // Read the requested MPPS status
            string statusValue = request.Dataset.GetSingleValueOrDefault(
                DicomTag.PerformedProcedureStepStatus,
                string.Empty);

            MppsStatus newStatus;

            try
            {
                // Convert the DICOM status to our strongly typed enum
                newStatus = MppsStatusConverter.FromDicom(statusValue);
            }
            catch (ArgumentException)
            {
                return new DicomNSetResponse(request, DicomStatus.InvalidAttributeValue);
            }

            // Update the existing MPPS record in SQLite
            bool updated = await _mppsPersistenceService.UpdateStatusAsync(
                sopInstanceUid,
                newStatus,
                DateTime.UtcNow);

            if (!updated)
            {
                Logger.LogWarning("MPPS N-SET failed for SOP Instance UID {Uid}", sopInstanceUid);
                return new DicomNSetResponse(request, DicomStatus.ProcessingFailure);
            }

            Logger.LogInformation("MPPS {Uid} updated to {Status}", sopInstanceUid, newStatus);

            return new DicomNSetResponse(request, DicomStatus.Success);
        }

        public async Task<DicomCStoreResponse> OnCStoreRequestAsync(DicomCStoreRequest request)
        {
            try
            {
                // Retrieve the received DICOM file
                DicomFile dicomFile = request.File;

                // Extract identifiers for logging
                string studyUid = dicomFile.Dataset.GetSingleValue<string>(DicomTag.StudyInstanceUID);

                string seriesUid = dicomFile.Dataset.GetSingleValue<string>(DicomTag.SeriesInstanceUID);

                string instanceUid = dicomFile.Dataset.GetSingleValue<string>(DicomTag.SOPInstanceUID);

                Logger.LogInformation("C-STORE received. Study: {StudyUid}, Series: {SeriesUid}, Instance: {InstanceUid}",
                    studyUid, seriesUid, instanceUid);

                // Persist the received DICOM instance
                string filePath = await _dicomStorageService.SaveAsync(dicomFile);

                Logger.LogInformation("DICOM instance saved to {FilePath}", filePath);

                // Acknowledge successful storage
                return new DicomCStoreResponse(request, DicomStatus.Success);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to store the received DICOM instance.");

                // Report a storage failure to the sending modality
                return new DicomCStoreResponse(request, DicomStatus.ProcessingFailure);
            }
        }

        public Task OnCStoreRequestExceptionAsync(string tempFileName, Exception e)
        {
            Logger.LogError(e, "C-STORE reception failed for temporary file {FileName}", tempFileName);

            return Task.CompletedTask;
        }
   
    }
}
