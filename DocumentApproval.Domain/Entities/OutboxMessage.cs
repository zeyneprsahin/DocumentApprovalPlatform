using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DocumentApproval.Domain.Entities
{
    public class OutboxMessage
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string MessageType { get; set; } = string.Empty;

        public string Payload { get; set; } = string.Empty;

        public string CorrelationId { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; }
            = DateTime.UtcNow;

        public DateTime? PublishedAtUtc { get; set; }

        public int Attempts { get; set; }

        public string? LastError { get; set; }
    }
}
