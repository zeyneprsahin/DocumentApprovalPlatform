using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DocumentApproval.Domain.Entities;

namespace DocumentApproval.Application.Interfaces;

public interface IDocumentAccessService
{
    Task<bool> CanReadAsync(
        Document document,
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> CanUploadVersionAsync(
        Document document,
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> CanApproveAsync(
        Document document,
        string userId,
        CancellationToken cancellationToken = default);
}

