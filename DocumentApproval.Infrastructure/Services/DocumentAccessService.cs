using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DocumentApproval.Application.Interfaces;
using DocumentApproval.Domain.Constants;
using DocumentApproval.Domain.Entities;
using DocumentApproval.Infrastructure.Identity;
using DocumentApproval.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DocumentApproval.Infrastructure.Services;

public class DocumentAccessService
    : IDocumentAccessService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public DocumentAccessService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<bool> CanReadAsync(
        Document document,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId);

        if (user == null)
            return false;

        if (document.OwnerId == userId &&
            await _users.IsInRoleAsync(user, Roles.Owner))
        {
            return true;
        }

        if (!await _users.IsInRoleAsync(
                user, Roles.Approver))
        {
            return false;
        }

        return await _db.DocumentAssignments.AnyAsync(
            x => x.DocumentId == document.Id &&
                 x.ApproverId == userId,
            cancellationToken);
    }

    public async Task<bool> CanUploadVersionAsync(
        Document document,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (document.OwnerId != userId)
            return false;

        var user = await _users.FindByIdAsync(userId);

        return user != null &&
            await _users.IsInRoleAsync(
                user, Roles.Owner);
    }

    public async Task<bool> CanApproveAsync(
        Document document,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (document.OwnerId == userId)
            return false;

        var user = await _users.FindByIdAsync(userId);

        if (user == null ||
            !await _users.IsInRoleAsync(
                user, Roles.Approver))
        {
            return false;
        }

        return await _db.DocumentAssignments.AnyAsync(
            x => x.DocumentId == document.Id &&
                 x.ApproverId == userId,
            cancellationToken);
    }
}

