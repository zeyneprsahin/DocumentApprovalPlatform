using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Domain.Enums;

namespace DocumentApproval.Domain.Entities
{
    public class ApprovalRecord
    {
        public Guid Id { get; private set; } = Guid.NewGuid();

        public Guid DocumentVersionId { get; private set; }

        public string ApproverId { get; private set; }
            = string.Empty;

        public ApprovalStatus Decision { get; private set; }

        public string? Reason { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }
            = DateTime.UtcNow;

        private ApprovalRecord() { }

        public ApprovalRecord(
            Guid documentVersionId,
            string approverId,
            ApprovalStatus decision,
            string? reason)
        {
            if (documentVersionId == Guid.Empty)
                throw new ArgumentException("Version is required.");

            if (string.IsNullOrWhiteSpace(approverId))
                throw new ArgumentException("Approver is required.");

            if (decision != ApprovalStatus.Approved &&
                decision != ApprovalStatus.Rejected)
                throw new ArgumentException("Invalid decision.");

            if (decision == ApprovalStatus.Rejected &&
                string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException(
                    "Rejection reason is required.");

            DocumentVersionId = documentVersionId;
            ApproverId = approverId;
            Decision = decision;
            Reason = reason;
        }
    }
}
