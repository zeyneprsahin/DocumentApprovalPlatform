using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Domain.Entities;

public class ProcessingAttempt
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid DocumentVersionId { get; private set; }

    public Guid MessageId { get; private set; }

    public int AttemptNumber { get; private set; }

    public bool IsSuccessful { get; private set; }

    public string? ErrorCode { get; private set; }

    public string CorrelationId { get; private set; }
        = string.Empty;

    public DateTime CreatedAtUtc { get; private set; }
        = DateTime.UtcNow;

    private ProcessingAttempt() { }

    public ProcessingAttempt(
        Guid documentVersionId,
        Guid messageId,
        int attemptNumber,
        bool isSuccessful,
        string? errorCode,
        string correlationId)
    {
        if (documentVersionId == Guid.Empty ||
            messageId == Guid.Empty ||
            attemptNumber < 1)
        {
            throw new ArgumentException(
                "Invalid processing attempt.");
        }

        DocumentVersionId = documentVersionId;
        MessageId = messageId;
        AttemptNumber = attemptNumber;
        IsSuccessful = isSuccessful;
        ErrorCode = errorCode;
        CorrelationId = correlationId;
    }
}
