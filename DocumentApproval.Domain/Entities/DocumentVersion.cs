using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Domain.Enums;

namespace DocumentApproval.Domain.Entities
{
    public class DocumentVersion
    {
        public Guid Id { get; private set; } = Guid.NewGuid();

        public Guid DocumentId { get; private set; }

        public int VersionNumber { get; private set; }

        public string OriginalFileName { get; private set; }
            = string.Empty;

        public string StoragePath { get; private set; }
            = string.Empty;

        public string ContentType { get; private set; }
            = string.Empty;

        public long FileSize { get; private set; }

        public string? Sha256Hash { get; private set; }

        public ProcessingStatus ProcessingStatus { get; private set; }
            = ProcessingStatus.Pending;

        public int RetryCount { get; private set; }

        public string? ErrorMessage { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }
            = DateTime.UtcNow;

        public DateTime? ProcessedAtUtc { get; private set; }

        private DocumentVersion() { }

        public DocumentVersion(
            Guid documentId,
            int versionNumber,
            string originalFileName,
            string storagePath,
            string contentType,
            long fileSize)
        {
            if (documentId == Guid.Empty)
                throw new ArgumentException("Document is required.");

            if (versionNumber < 1)
                throw new ArgumentException("Invalid version.");

            if (fileSize <= 0)
                throw new ArgumentException("Invalid file size.");

            if (string.IsNullOrWhiteSpace(originalFileName) ||
                string.IsNullOrWhiteSpace(storagePath) ||
                string.IsNullOrWhiteSpace(contentType))
                throw new ArgumentException("File information is required.");

            DocumentId = documentId;
            VersionNumber = versionNumber;
            OriginalFileName = originalFileName;
            StoragePath = storagePath;
            ContentType = contentType;
            FileSize = fileSize;
        }

        public void MarkAsProcessing()
        {
            if (ProcessingStatus != ProcessingStatus.Pending)
                throw new InvalidOperationException(
                    "Only pending documents can start processing.");

            ProcessingStatus = ProcessingStatus.Processing;
        }

        public void MarkAsCompleted(
            string hash,
            string verifiedContentType,
            long verifiedFileSize)
        {
            if (ProcessingStatus != ProcessingStatus.Processing)
                throw new InvalidOperationException(
                    "Invalid processing transition.");

            if (string.IsNullOrWhiteSpace(hash) ||
                string.IsNullOrWhiteSpace(verifiedContentType) ||
                verifiedFileSize <= 0)
                throw new ArgumentException("Invalid metadata.");

            Sha256Hash = hash;
            ContentType = verifiedContentType;
            FileSize = verifiedFileSize;
            ProcessingStatus = ProcessingStatus.Completed;
            ProcessedAtUtc = DateTime.UtcNow;
            ErrorMessage = null;
        }

        public void MarkAsFailed(string error)
        {
            if (ProcessingStatus != ProcessingStatus.Processing)
                throw new InvalidOperationException(
                    "Invalid failure transition.");

            RetryCount++;
            ErrorMessage = error;
            ProcessingStatus = ProcessingStatus.Failed;
            ProcessedAtUtc = DateTime.UtcNow;
        }

        public void MarkForRetry()
        {
            if (ProcessingStatus != ProcessingStatus.Failed)
                throw new InvalidOperationException(
                    "Only failed jobs can be retried.");

            if (RetryCount >= 3)
                throw new InvalidOperationException(
                    "Retry limit exceeded.");

            ProcessingStatus = ProcessingStatus.Pending;
            ProcessedAtUtc = null;
        }

        public void RecoverInterruptedProcessing()
        {
            if (ProcessingStatus != ProcessingStatus.Processing)
            {
                throw new InvalidOperationException(
                    "Only interrupted processing can be recovered.");
            }

            ProcessingStatus = ProcessingStatus.Pending;
            ProcessedAtUtc = null;
        }

    }

}
