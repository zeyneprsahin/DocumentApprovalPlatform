
using System.Security.Claims;
using DocumentApproval.Application.DTOs.Documents;
using DocumentApproval.Domain.Constants;
using DocumentApproval.Domain.Entities;
using DocumentApproval.Infrastructure.Identity;
using DocumentApproval.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DocumentApproval.API.Controllers;

[ApiController]
[Route("api/documents/{documentId:guid}/assignments")]
[Authorize(Roles = Roles.Admin)]
public class DocumentAssignmentsController
    : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public DocumentAssignmentsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    private string AdminId =>
        User.FindFirstValue(
            ClaimTypes.NameIdentifier) ?? string.Empty;

    private async Task<bool> IsCurrentAdminAsync()
    {
        var user = await _users.FindByIdAsync(AdminId);

        return user != null &&
            await _users.IsInRoleAsync(user, Roles.Admin);
    }

    [HttpPost]
    public async Task<IActionResult> Assign(
        Guid documentId,
        AssignApproverRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsCurrentAdminAsync())
            return Forbid();

        var document = await _db.Documents
            .FirstOrDefaultAsync(
                x => x.Id == documentId,
                cancellationToken);

        if (document == null)
            return NotFound();

        if (document.OwnerId == request.ApproverId)
        {
            return BadRequest(new
            {
                message =
                    "Document owners cannot approve " +
                    "their own documents."
            });
        }

        var approver = await _users.FindByIdAsync(
            request.ApproverId);

        if (approver == null ||
            !await _users.IsInRoleAsync(
                approver, Roles.Approver))
        {
            return BadRequest(new
            {
                message = "Invalid approver."
            });
        }

        bool exists = await _db.DocumentAssignments
            .AnyAsync(x =>
                x.DocumentId == documentId &&
                x.ApproverId == request.ApproverId,
                cancellationToken);

        if (exists)
        {
            return Conflict(new
            {
                message =
                    "Approver is already assigned."
            });
        }

        var assignment = new DocumentAssignment(
            documentId,
            request.ApproverId,
            AdminId);

        _db.DocumentAssignments.Add(assignment);

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg &&
                  pg.SqlState ==
                    PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new
            {
                message =
                    "Approver is already assigned."
            });
        }

        return StatusCode(201, new
        {
            assignment.Id,
            assignment.DocumentId,
            assignment.ApproverId,
            assignment.AssignedAtUtc
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAssignments(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        if (!await IsCurrentAdminAsync())
            return Forbid();

        if (!await _db.Documents.AnyAsync(
                x => x.Id == documentId,
                cancellationToken))
        {
            return NotFound();
        }

        var assignments =
            await _db.DocumentAssignments
                .AsNoTracking()
                .Where(x => x.DocumentId == documentId)
                .Select(x => new
                {
                    x.Id,
                    x.ApproverId,
                    x.AssignedAtUtc
                })
                .ToListAsync(cancellationToken);

        return Ok(assignments);
    }

    [HttpDelete("{approverId}")]
    public async Task<IActionResult> RemoveAssignment(
        Guid documentId,
        string approverId,
        CancellationToken cancellationToken)
    {
        if (!await IsCurrentAdminAsync())
            return Forbid();

        var assignment =
            await _db.DocumentAssignments
                .FirstOrDefaultAsync(x =>
                    x.DocumentId == documentId &&
                    x.ApproverId == approverId,
                    cancellationToken);

        if (assignment == null)
            return NotFound();

        _db.DocumentAssignments.Remove(assignment);

        await _db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}

