using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DocumentApproval.Domain.Entities;
using Xunit;

namespace DocumentApproval.UnitTests;

public class ProcessingAttemptTests
{
    [Fact]
    public void SuccessfulAttempt_ShouldPreserveMetadata()
    {
        var versionId = Guid.NewGuid();
        var messageId = Guid.NewGuid();

        var attempt = new ProcessingAttempt(
            versionId,
            messageId,
            1,
            true,
            null,
            "trace-123");

        Assert.Equal(
            versionId,
            attempt.DocumentVersionId);

        Assert.Equal(
            messageId,
            attempt.MessageId);

        Assert.True(attempt.IsSuccessful);

        Assert.Null(attempt.ErrorCode);
    }

    [Fact]
    public void FailedAttempt_ShouldPreserveError()
    {
        var attempt = new ProcessingAttempt(
            Guid.NewGuid(),
            Guid.NewGuid(),
            2,
            false,
            "INVALID_DOCUMENT_CONTENT",
            "trace-456");

        Assert.False(attempt.IsSuccessful);

        Assert.Equal(2, attempt.AttemptNumber);

        Assert.Equal(
            "INVALID_DOCUMENT_CONTENT",
            attempt.ErrorCode);
    }

    [Fact]
    public void InvalidAttemptNumber_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            new ProcessingAttempt(
                Guid.NewGuid(),
                Guid.NewGuid(),
                0,
                false,
                "ERROR",
                "trace-123"));
    }

    [Fact]
    public void EmptyMessageId_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            new ProcessingAttempt(
                Guid.NewGuid(),
                Guid.Empty,
                1,
                true,
                null,
                "trace-123"));
    }
}

