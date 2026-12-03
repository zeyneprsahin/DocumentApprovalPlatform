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
    public class DocumentVersionTests
    {
        private static DocumentVersion CreateVersion()
        {
            return new DocumentVersion(
                Guid.NewGuid(),
                1,
                "test.pdf",
                "test-storage.pdf",
                "application/pdf",
                1024);
        }

        [Fact]
        public void NewVersion_ShouldBePending()
        {
            var version = CreateVersion();

            Assert.Equal(
                ProcessingStatus.Pending,
                version.ProcessingStatus);
        }

        [Fact]
        public void PendingVersion_CanStartProcessing()
        {
            var version = CreateVersion();

            version.MarkAsProcessing();

            Assert.Equal(
                ProcessingStatus.Processing,
                version.ProcessingStatus);
        }

        [Fact]
        public void ProcessingVersion_CanComplete()
        {
            var version = CreateVersion();

            version.MarkAsProcessing();

            string hash = new string('a', 64);

            version.MarkAsCompleted(
                hash, "application/pdf", 1024);

            Assert.Equal(
                ProcessingStatus.Completed,
                version.ProcessingStatus);

            Assert.Equal(hash, version.Sha256Hash);
            Assert.NotNull(version.ProcessedAtUtc);
        }

        [Fact]
        public void PendingVersion_CannotCompleteDirectly()
        {
            var version = CreateVersion();

            Assert.Throws<InvalidOperationException>(() =>
                version.MarkAsCompleted(
                    new string('a', 64),
                    "application/pdf",
                    1024));
        }

        [Fact]
        public void FailedVersion_CanBeRetried()
        {
            var version = CreateVersion();

            version.MarkAsProcessing();
            version.MarkAsFailed("Processing failed");
            version.MarkForRetry();

            Assert.Equal(
                ProcessingStatus.Pending,
                version.ProcessingStatus);

            Assert.Equal(1, version.RetryCount);
        }

        [Fact]
        public void Version_CannotExceedRetryLimit()
        {
            var version = CreateVersion();

            for (int i = 0; i < 3; i++)
            {
                version.MarkAsProcessing();
                version.MarkAsFailed("Processing failed");

                if (i < 2)
                    version.MarkForRetry();
            }

            Assert.Throws<InvalidOperationException>(
                () => version.MarkForRetry());
        }

        [Fact]
        public void CompletedVersion_CannotStartAgain()
        {
            var version = CreateVersion();

            version.MarkAsProcessing();

            version.MarkAsCompleted(
                new string('a', 64),
                "application/pdf",
                1024);

            Assert.Throws<InvalidOperationException>(
                () => version.MarkAsProcessing());
        }

        [Fact]
        public void InterruptedProcessing_ShouldBeRecoverable()
        {
            var version = CreateVersion();

            version.MarkAsProcessing();

            version.RecoverInterruptedProcessing();

            Assert.Equal(
                ProcessingStatus.Pending,
                version.ProcessingStatus);
        }

        [Fact]
        public void CompletedVersion_CannotBeRecovered()
        {
            var version = CreateVersion();

            version.MarkAsProcessing();

            version.MarkAsCompleted(
                new string('a', 64),
                "application/pdf",
                1024);

            Assert.Throws<InvalidOperationException>(() =>
                version.RecoverInterruptedProcessing());
        }

        [Fact]
        public void RecoveredVersion_CanComplete()
        {
            var version = CreateVersion();

            version.MarkAsProcessing();

            version.RecoverInterruptedProcessing();

            version.MarkAsProcessing();

            version.MarkAsCompleted(
                new string('b', 64),
                "application/pdf",
                1024);

            Assert.Equal(
                ProcessingStatus.Completed,
                version.ProcessingStatus);
        }

    }
}
