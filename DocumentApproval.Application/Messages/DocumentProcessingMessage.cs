using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Application.Messages;

public class DocumentProcessingMessage
{
    public Guid MessageId { get; set; }

    public Guid DocumentId { get; set; }

    public Guid DocumentVersionId { get; set; }

    public string CorrelationId { get; set; }
        = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
        = DateTime.UtcNow;
}

