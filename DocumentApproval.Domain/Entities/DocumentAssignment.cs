using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Domain.Entities;

public class DocumentAssignment
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid DocumentId { get; private set; }

    public string ApproverId { get; private set; }
        = string.Empty;

    public string AssignedById { get; private set; }
        = string.Empty;

    public DateTime AssignedAtUtc { get; private set; }
        = DateTime.UtcNow;

    private DocumentAssignment() { }

    public DocumentAssignment(
        Guid documentId,
        string approverId,
        string assignedById)
    {
        if (documentId == Guid.Empty)
            throw new ArgumentException(
                "Document is required.");

        if (string.IsNullOrWhiteSpace(approverId))
            throw new ArgumentException(
                "Approver is required.");

        if (string.IsNullOrWhiteSpace(assignedById))
            throw new ArgumentException(
                "Administrator is required.");

        DocumentId = documentId;
        ApproverId = approverId;
        AssignedById = assignedById;
    }
}

