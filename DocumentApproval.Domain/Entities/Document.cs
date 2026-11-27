using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Domain.Enums;

namespace DocumentApproval.Domain.Entities
{
    public class Document
    {
        public Guid Id { get; private set; } = Guid.NewGuid();

        public string OwnerId { get; private set; } = string.Empty;

        public string Title { get; private set; } = string.Empty;

        public int CurrentVersionNumber { get; private set; } = 1;

        public ApprovalStatus ApprovalStatus { get; private set; }
            = ApprovalStatus.Pending;

        public DateTime CreatedAtUtc { get; private set; }
            = DateTime.UtcNow;

        private Document() { }

        public Document(string ownerId, string title)
        {
            if (string.IsNullOrWhiteSpace(ownerId))
                throw new ArgumentException("Owner is required.");

            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Title is required.");

            OwnerId = ownerId;
            Title = title.Trim();
        }

        public void Approve()
        {
            if (ApprovalStatus != ApprovalStatus.Pending)
                throw new InvalidOperationException(
                    "Document already has a decision.");

            ApprovalStatus = ApprovalStatus.Approved;
        }

        public void Reject(string reason)
        {
            if (ApprovalStatus != ApprovalStatus.Pending)
                throw new InvalidOperationException(
                    "Document already has a decision.");

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException(
                    "Rejection reason is required.");

            ApprovalStatus = ApprovalStatus.Rejected;
        }

        public void StartNewVersion()
        {
            CurrentVersionNumber++;
            ApprovalStatus = ApprovalStatus.Pending;
        }
    }
}
