using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Application.DTOs.Documents;

public class ApprovalRecordResponse
{
    public Guid Id { get; set; }

    public Guid DocumentVersionId { get; set; }

    public int VersionNumber { get; set; }

    public string ApproverId { get; set; }
        = string.Empty;

    public string Decision { get; set; }
        = string.Empty;

    public string? Reason { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}

