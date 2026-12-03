using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Domain.Entities;
using DocumentApproval.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DocumentApproval.Infrastructure.Persistence
{
    public class ApplicationDbContext
     : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Document> Documents => Set<Document>();

        public DbSet<DocumentVersion> DocumentVersions
            => Set<DocumentVersion>();

        public DbSet<ApprovalRecord> ApprovalRecords
            => Set<ApprovalRecord>();

        public DbSet<OutboxMessage> OutboxMessages
            => Set<OutboxMessage>();

        public DbSet<DocumentAssignment> DocumentAssignments
            => Set<DocumentAssignment>();
        public DbSet<ProcessingAttempt> ProcessingAttempts
             => Set<ProcessingAttempt>();

        protected override void OnModelCreating(
            ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Document>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.Title)
                    .IsRequired()
                    .HasMaxLength(250);

                entity.Property(x => x.OwnerId)
                    .IsRequired();

                entity.HasIndex(x => x.OwnerId);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property<uint>("xmin")
                    .IsRowVersion();
            });

            builder.Entity<DocumentVersion>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => new
                {
                    x.DocumentId,
                    x.VersionNumber
                }).IsUnique();

                entity.HasOne<Document>()
                    .WithMany()
                    .HasForeignKey(x => x.DocumentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(x => x.OriginalFileName)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(x => x.StoragePath)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(x => x.ContentType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(x => x.Sha256Hash)
                    .HasMaxLength(64);

                entity.Property<uint>("xmin")
                    .IsRowVersion();
            });

            builder.Entity<ApprovalRecord>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => x.DocumentVersionId)
                    .IsUnique();

                entity.Property(x => x.Reason)
                    .HasMaxLength(2000);

                entity.HasOne<DocumentVersion>()
                    .WithMany()
                    .HasForeignKey(x => x.DocumentVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.ApproverId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<OutboxMessage>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.Payload)
                    .IsRequired();

                entity.Property(x => x.MessageType)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.HasIndex(x => new
                {
                    x.PublishedAtUtc,
                    x.CreatedAtUtc
                });
            });


            builder.Entity<DocumentAssignment>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => new
                {
                    x.DocumentId,
                    x.ApproverId
                }).IsUnique();

                entity.HasOne<Document>()
                    .WithMany()
                    .HasForeignKey(x => x.DocumentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.ApproverId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.AssignedById)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ProcessingAttempt>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => new
                {
                    x.DocumentVersionId,
                    x.AttemptNumber
                }).IsUnique();

                entity.Property(x => x.ErrorCode)
                    .HasMaxLength(200);

                entity.Property(x => x.CorrelationId)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.HasOne<DocumentVersion>()
                    .WithMany()
                    .HasForeignKey(x => x.DocumentVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });


        }
    }
}
