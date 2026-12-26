using MedicalIntegrationDemo.Data;
using MedicalIntegrationDemo.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace DicomMwlServer.Services
{
    public sealed class MppsPersistenceService(IDbContextFactory<RisDbContext> dbFactory)
    {
        private readonly IDbContextFactory<RisDbContext> _dbFactory = dbFactory;

        public async Task<bool> CreateAsync(string sopInstanceUid,
                                            string accessionNumber,
                                            string modalityAeTitle,
                                            DateTime startedAtUtc,
                                            CancellationToken cancellationToken = default)
        {
            // Create an independent DbContext for this operation
            await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

            // Find the RIS imaging order by accession number
            var imagingOrder = await db.ImagingOrders
                .FirstOrDefaultAsync(o => o.AccessionNumber == accessionNumber, cancellationToken);

            if (imagingOrder is null)
            {
                return false;
            }

            // Prevent duplicate MPPS creation
            bool alreadyExists = await db.PerformedProcedureSteps
                .AnyAsync(p => p.SopInstanceUid == sopInstanceUid, cancellationToken);

            if (alreadyExists)
            {
                return false;
            }

            // Create the performed procedure step
            var procedure = new PerformedProcedureStep
            {
                SopInstanceUid = sopInstanceUid,
                ImagingOrderId = imagingOrder.Id,
                Status = MppsStatus.InProgress, // "IN PROGRESS",
                ModalityAeTitle = modalityAeTitle,
                StartedAtUtc = startedAtUtc
            };

            db.PerformedProcedureSteps.Add(procedure);

            // Persist the new MPPS record
            await db.SaveChangesAsync(cancellationToken);

            return true;
        }


        public async Task<bool> UpdateStatusAsync(string sopInstanceUid,
                                                  MppsStatus newStatus,
                                                  DateTime completedAtUtc,
                                                  CancellationToken cancellationToken = default)
        {
            // Validate the requested final status
            if (newStatus != MppsStatus.Completed && newStatus != MppsStatus.Discontinued)
            {
                return false;
            }

            // Create an independent DbContext for this operation
            await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

            // Find the existing MPPS instance
            var procedure = await db.PerformedProcedureSteps
                .FirstOrDefaultAsync(
                    p => p.SopInstanceUid == sopInstanceUid,
                    cancellationToken);

            if (procedure is null)
            {
                return false;
            }

            // Only an in-progress procedure can be finalized
            if (procedure.Status != MppsStatus.InProgress /*"IN PROGRESS"*/)
            {
                return false;
            }

            // Update the performed procedure status
            procedure.Status = newStatus;
            procedure.CompletedAtUtc = completedAtUtc;

            // Persist the status change
            await db.SaveChangesAsync(cancellationToken);

            return true;
        }

    }
}
