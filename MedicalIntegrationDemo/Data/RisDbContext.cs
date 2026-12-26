using MedicalIntegrationDemo.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace MedicalIntegrationDemo.Data
{
    public class RisDbContext : DbContext
    {
        public RisDbContext(DbContextOptions<RisDbContext> options) : base(options)
        {
        }

        public DbSet<Patient> Patients => Set<Patient>();
        public DbSet<ImagingOrder> ImagingOrders => Set<ImagingOrder>();
        public DbSet<ProcessedHl7Message> ProcessedHl7Messages => Set<ProcessedHl7Message>();
        public DbSet<PerformedProcedureStep> PerformedProcedureSteps => Set<PerformedProcedureStep>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Patient
            modelBuilder.Entity<Patient>(entity =>
            {
                entity.HasKey(p => p.Id);

                entity.Property(p => p.PatientIdentifier)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(p => p.AssigningAuthority)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.HasIndex(p => new
                {
                    p.AssigningAuthority,
                    p.PatientIdentifier
                }).IsUnique();

                entity.HasMany(p => p.ImagingOrders)
                    .WithOne(o => o.Patient)
                    .HasForeignKey(o => o.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure ImagingOrder
            modelBuilder.Entity<ImagingOrder>(entity =>
            {
                entity.HasKey(o => o.Id);

                entity.Property(o => o.PlacerOrderNumber)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(o => o.OrderControl)
                    .IsRequired()
                    .HasMaxLength(10);

                entity.Property(o => o.ProcedureCode)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(o => o.AccessionNumber)
                    .HasMaxLength(100);
            });

            // Configure ProcessedHl7Message
            modelBuilder.Entity<ProcessedHl7Message>(entity =>
            {
                entity.HasKey(m => m.Id);

                entity.Property(m => m.SendingApplication)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(m => m.SendingFacility)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(m => m.MessageControlId)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(m => m.AcknowledgmentCode)
                    .IsRequired()
                    .HasMaxLength(2);

                // Prevent duplicate processing of the same HL7 message
                entity.HasIndex(m => new
                {
                    m.SendingApplication,
                    m.SendingFacility,
                    m.MessageControlId
                }).IsUnique();
            });

            modelBuilder.Entity<PerformedProcedureStep>(entity =>
            {
                // Explicitly define the database table name
                entity.ToTable("PerformedProcedureSteps");
                entity.HasKey(p => p.Id);
                entity.Property(p => p.SopInstanceUid).IsRequired().HasMaxLength(64);
                entity.HasIndex(p => p.SopInstanceUid).IsUnique();
                entity.Property(p => p.Status).HasConversion<MppsStatusValueConverter>().IsRequired().HasMaxLength(16);
                entity.Property(p => p.ModalityAeTitle).IsRequired().HasMaxLength(16);

                entity.HasOne(p => p.ImagingOrder)
                    .WithMany(o => o.PerformedProcedureSteps)
                    .HasForeignKey(p => p.ImagingOrderId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        }


    }
}
