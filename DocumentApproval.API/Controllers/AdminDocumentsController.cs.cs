
using System.Security.Claims;
using DocumentApproval.Domain.Constants;
using DocumentApproval.Infrastructure.Identity;
using DocumentApproval.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentApproval.API.Controllers;

[ApiController]
[Route("api/admin/documents")]
[Authorize(Roles = Roles.Admin)]
public class AdminDocumentsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public AdminDocumentsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> GetDocuments(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var user = await _users.FindByIdAsync(userId);

        if (user == null ||
            !await _users.IsInRoleAsync(user, Roles.Admin))
        {
            return Forbid();
        }

        if (page < 1 || page > 10000 ||
            pageSize < 1 || pageSize > 100)
        {
            return BadRequest();
        }

        var query = _db.Documents.AsNoTracking();

        var total = await query.CountAsync(
            cancellationToken);

        var documents = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.OwnerId,
                x.Title,
                x.CurrentVersionNumber,
                x.ApprovalStatus,
                x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            page,
            pageSize,
            total,
            items = documents.Select(x => new
            {
                x.Id,
                x.OwnerId,
                x.Title,
                x.CurrentVersionNumber,
                approvalStatus =
                    x.ApprovalStatus.ToString(),
                x.CreatedAtUtc
            })
        });
    }
}

