using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Application.DTOs.Documents;

public class DocumentVersionResponse
{
    public Guid Id { get; set; }

    public int VersionNumber { get; set; }

    public string OriginalFileName { get; set; }
        = string.Empty;

    public string ContentType { get; set; }
        = string.Empty;

    public long FileSize { get; set; }

    public string? Sha256Hash { get; set; }

    public string ProcessingStatus { get; set; }
        = string.Empty;

    public int RetryCount { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? ProcessedAtUtc { get; set; }
}

