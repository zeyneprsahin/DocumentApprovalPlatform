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
    public class DocumentTests
    {
        [Fact]
        public void NewDocument_ShouldBePending()
        {
            var document = new Document(
                "user-123", "Test Document");

            Assert.Equal(
                ApprovalStatus.Pending,
                document.ApprovalStatus);
        }

        [Fact]
        public void Approve_ShouldChangeStatus()
        {
            var document = new Document(
                "user-123", "Test Document");

            document.Approve();

            Assert.Equal(
                ApprovalStatus.Approved,
                document.ApprovalStatus);
        }

        [Fact]
        public void Reject_WithoutReason_ShouldThrow()
        {
            var document = new Document(
                "user-123", "Test Document");

            Assert.Throws<ArgumentException>(
                () => document.Reject(""));
        }




        [Fact]
        public void NewVersion_ShouldResetApproval()
        {
            var document = new Document(
                "user-123", "Test Document");

            document.Approve();
            document.StartNewVersion();

            Assert.Equal(2, document.CurrentVersionNumber);
            Assert.Equal(
                ApprovalStatus.Pending,
                document.ApprovalStatus);
        }
    }
}
