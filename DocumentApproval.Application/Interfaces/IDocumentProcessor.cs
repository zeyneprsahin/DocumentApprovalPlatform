using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Application.Models;
using DocumentApproval.Domain.Entities;

namespace DocumentApproval.Application.Interfaces;

public interface IDocumentProcessor
{
    Task<DocumentMetadata> ProcessAsync(
        DocumentVersion version,
        CancellationToken cancellationToken = default);
}

