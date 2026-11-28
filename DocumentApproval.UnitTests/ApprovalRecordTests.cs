using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Domain.Entities;
using DocumentApproval.Domain.Enums;
using Xunit;

namespace DocumentApproval.UnitTests
{
    public class ApprovalRecordTests
    {
        [Fact]
        public void Approval_ShouldCreateHistoryRecord()
        {
            var record = new ApprovalRecord(
                Guid.NewGuid(),
                "approver-1",
                ApprovalStatus.Approved,
                null);

            Assert.Equal(
                ApprovalStatus.Approved,
                record.Decision);

            Assert.Equal("approver-1", record.ApproverId);
        }

        [Fact]
        public void Rejection_RequiresReason()
        {
            Assert.Throws<ArgumentException>(() =>
                new ApprovalRecord(
                    Guid.NewGuid(),
                    "approver-1",
                    ApprovalStatus.Rejected,
                    ""));
        }

        [Fact]
        public void Pending_IsNotValidDecision()
        {
            Assert.Throws<ArgumentException>(() =>
                new ApprovalRecord(
                    Guid.NewGuid(),
                    "approver-1",
                    ApprovalStatus.Pending,
                    null));
        }

        [Fact]
        public void Rejection_ShouldPreserveReason()
        {
            var record = new ApprovalRecord(
                Guid.NewGuid(),
                "approver-1",
                ApprovalStatus.Rejected,
                "Document is incomplete.");

            Assert.Equal(
                "Document is incomplete.",
                record.Reason);
        }
    }
}
