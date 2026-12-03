
using System.Data;
using System.Security.Claims;
using DocumentApproval.Application.DTOs.Documents;
using DocumentApproval.Application.Interfaces;
using DocumentApproval.Application.Services;
using DocumentApproval.Domain.Constants;
using DocumentApproval.Domain.Entities;
using DocumentApproval.Domain.Enums;
using DocumentApproval.Infrastructure.Identity;
using DocumentApproval.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DocumentApproval.API.Controllers;

[ApiController]
[Authorize]
[Route("api/documents/{documentId:guid}")]
public class ApprovalsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IDocumentAccessService _access;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<ApprovalsController> _logger;

    public ApprovalsController(
        ApplicationDbContext db,
        IDocumentAccessService access,
        UserManager<ApplicationUser> users,
        ILogger<ApprovalsController> logger)
    {
        _db = db;
        _access = access;
        _users = users;
        _logger = logger;
    }

    private string CurrentUserId =>
        User.FindFirstValue(
            ClaimTypes.NameIdentifier)
        ?? string.Empty;

    [HttpPost("approve")]
    [Authorize(Roles = Roles.Approver)]
    public Task<IActionResult> Approve(
        Guid documentId,
        ApprovalRequest request,
        CancellationToken cancellationToken)
    {
        return DecideAsync(
            documentId,
            request.VersionNumber,
            ApprovalStatus.Approved,
            null,
            cancellationToken);
    }

    [HttpPost("reject")]
    [Authorize(Roles = Roles.Approver)]
    public Task<IActionResult> Reject(
        Guid documentId,
        RejectRequest request,
        CancellationToken cancellationToken)
    {
        return DecideAsync(
            documentId,
            request.VersionNumber,
            ApprovalStatus.Rejected,
            request.Reason?.Trim(),
            cancellationToken);
    }

    private async Task<IActionResult> DecideAsync(
        Guid documentId,
        int versionNumber,
        ApprovalStatus decision,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (decision == ApprovalStatus.Rejected &&
            string.IsNullOrWhiteSpace(reason))
        {
            return BadRequest(new
            {
                message = "Rejection reason is required."
            });
        }

        try
        {
            await using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            var document = await _db.Documents
                .FirstOrDefaultAsync(
                    x => x.Id == documentId,
                    cancellationToken);

            if (document == null)
                return NotFound();

            var user = await _users.FindByIdAsync(
                CurrentUserId);

            if (user == null)
                return Unauthorized();

            bool hasApproverRole =
                await _users.IsInRoleAsync(
                    user,
                    Roles.Approver);

            bool isAssigned =
                await _db.DocumentAssignments.AnyAsync(
                    x => x.DocumentId == documentId &&
                         x.ApproverId == CurrentUserId,
                    cancellationToken);

            if (!hasApproverRole ||
                !isAssigned ||
                document.OwnerId == CurrentUserId)
            {
                return NotFound();
            }

            if (document.CurrentVersionNumber !=
                versionNumber)
            {
                return Conflict(new
                {
                    message =
                        "Document version has changed."
                });
            }

            var version = await _db.DocumentVersions
                .FirstOrDefaultAsync(
                    x => x.DocumentId == documentId &&
                         x.VersionNumber == versionNumber,
                    cancellationToken);

            if (version == null)
                return NotFound();

            if (!ApprovalRules.CanDecide(
                    document,
                    version,
                    CurrentUserId,
                    hasApproverRole,
                    isAssigned))
            {
                return Conflict(new
                {
                    message =
                        "Document is not eligible " +
                        "for an approval decision."
                });
            }

            bool alreadyDecided =
                await _db.ApprovalRecords.AnyAsync(
                    x => x.DocumentVersionId == version.Id,
                    cancellationToken);

            if (alreadyDecided)
            {
                return Conflict(new
                {
                    message =
                        "This version already has a decision."
                });
            }

            if (decision == ApprovalStatus.Approved)
            {
                document.Approve();
            }
            else
            {
                document.Reject(reason!);
            }

            var record = new ApprovalRecord(
                version.Id,
                CurrentUserId,
                decision,
                reason);

            _db.ApprovalRecords.Add(record);

            await _db.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            _logger.LogInformation(
                "Document {DocumentId}, version " +
                "{VersionNumber}, decision {Decision}, " +
                "record {ApprovalRecordId}. " +
                "TraceId: {TraceId}",
                documentId,
                versionNumber,
                decision,
                record.Id,
                HttpContext.TraceIdentifier);

            return Ok(new
            {
                documentId,
                versionNumber,
                approvalStatus = decision.ToString(),
                approvalRecordId = record.Id,
                record.CreatedAtUtc
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message =
                    "Document was modified. Refresh and retry."
            });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg &&
                  IsConflict(pg))
        {
            return Conflict(new
            {
                message =
                    "A conflicting operation occurred."
            });
        }
        catch (PostgresException ex)
            when (IsConflict(ex))
        {
            return Conflict(new
            {
                message =
                    "A conflicting operation occurred."
            });
        }
    }

    [HttpGet("approval-history")]
    public async Task<IActionResult> GetHistory(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await _db.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == documentId,
                cancellationToken);

        if (document == null ||
            !await _access.CanReadAsync(
                document,
                CurrentUserId,
                cancellationToken))
        {
            return NotFound();
        }

        var records = await
            (from approval in _db.ApprovalRecords
                .AsNoTracking()
             join version in _db.DocumentVersions
                .AsNoTracking()
             on approval.DocumentVersionId equals version.Id
             where version.DocumentId == documentId
             orderby approval.CreatedAtUtc descending
             select new
             {
                 approval.Id,
                 approval.DocumentVersionId,
                 version.VersionNumber,
                 approval.ApproverId,
                 approval.Decision,
                 approval.Reason,
                 approval.CreatedAtUtc
             })
            .ToListAsync(cancellationToken);

        return Ok(records.Select(x =>
            new ApprovalRecordResponse
            {
                Id = x.Id,
                DocumentVersionId =
                    x.DocumentVersionId,
                VersionNumber =
                    x.VersionNumber,
                ApproverId = x.ApproverId,
                Decision = x.Decision.ToString(),
                Reason = x.Reason,
                CreatedAtUtc = x.CreatedAtUtc
            }));
    }

    private static bool IsConflict(
        PostgresException exception)
    {
        return exception.SqlState ==
                   PostgresErrorCodes.UniqueViolation ||
               exception.SqlState ==
                   PostgresErrorCodes.SerializationFailure ||
               exception.SqlState ==
                   PostgresErrorCodes.DeadlockDetected;
    }
}

