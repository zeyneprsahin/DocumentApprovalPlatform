using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Application.DTOs.Documents;

public class DocumentResponse
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string OwnerId { get; set; } = string.Empty;

    public int CurrentVersionNumber { get; set; }

    public string ApprovalStatus { get; set; }
        = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public List<DocumentVersionResponse> Versions
    { get; set; } = new();
}

