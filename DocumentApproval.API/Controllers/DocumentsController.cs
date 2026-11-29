
using System.Security.Claims;
using System.Text.Json;
using DocumentApproval.API.Models;
using DocumentApproval.Application.DTOs.Documents;
using DocumentApproval.Application.Exceptions;
using DocumentApproval.Application.Interfaces;
using DocumentApproval.Application.Messages;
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
[Route("api/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private const long MaxRequestSize =
        12 * 1024 * 1024;

    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _storage;
    private readonly IDocumentAccessService _access;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        ApplicationDbContext db,
        IFileStorage storage,
        IDocumentAccessService access,
        UserManager<ApplicationUser> users,
        ILogger<DocumentsController> logger)
    {
        _db = db;
        _storage = storage;
        _access = access;
        _users = users;
        _logger = logger;
    }

    private string CurrentUserId =>
        User.FindFirstValue(
            ClaimTypes.NameIdentifier) ?? string.Empty;

    // 1. Upload a new document

    [HttpPost]
    [Authorize(Roles = Roles.Owner)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<IActionResult> Upload(
        [FromForm] UploadDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(
            CurrentUserId);

        if (user == null ||
            !await _users.IsInRoleAsync(user, Roles.Owner))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(new
            {
                message = "Document title is required."
            });
        }

        StoredFile storedFile;

        try
        {
            await using var stream =
                request.File.OpenReadStream();

            storedFile = await _storage.SaveAsync(
                stream,
                request.File.FileName,
                request.File.Length,
                cancellationToken);
        }
        catch (FileTooLargeException ex)
        {
            return StatusCode(413, new
            {
                message = ex.Message
            });
        }
        catch (FileValidationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }

        var document = new Document(
            CurrentUserId,
            request.Title.Trim());

        var version = new DocumentVersion(
            document.Id,
            1,
            storedFile.OriginalFileName,
            storedFile.StoragePath,
            storedFile.ContentType,
            storedFile.FileSize);

        var outbox = CreateOutboxMessage(
            document.Id,
            version.Id);

        _db.Documents.Add(document);
        _db.DocumentVersions.Add(version);
        _db.OutboxMessages.Add(outbox);

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Document {DocumentId}, version {VersionId} " +
            "accepted. CorrelationId: {CorrelationId}",
            document.Id,
            version.Id,
            outbox.CorrelationId);

        return AcceptedAtAction(
            nameof(GetById),
            new { id = document.Id },
            new
            {
                documentId = document.Id,
                versionId = version.Id,
                versionNumber = 1,
                processingStatus = "Pending",
                approvalStatus = "Pending",
                correlationId = outbox.CorrelationId
            });
    }

    // 2. List accessible documents

    [HttpGet]
    public async Task<IActionResult> GetAll(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || page > 10000 ||
            pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "Invalid pagination parameters."
            });
        }

        var user = await _users.FindByIdAsync(
            CurrentUserId);

        if (user == null)
            return Unauthorized();

        bool isOwner = await _users.IsInRoleAsync(
            user, Roles.Owner);

        bool isApprover = await _users.IsInRoleAsync(
            user, Roles.Approver);

        var userId = CurrentUserId;

        var query = _db.Documents
            .AsNoTracking()
            .Where(document =>
                (isOwner &&
                 document.OwnerId == userId) ||
                (isApprover &&
                 _db.DocumentAssignments.Any(a =>
                    a.DocumentId == document.Id &&
                    a.ApproverId == userId)));

        int total = await query.CountAsync(
            cancellationToken);

        var documents = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var ids = documents.Select(x => x.Id).ToList();

        var currentVersions = await _db.DocumentVersions
            .AsNoTracking()
            .Where(v => ids.Contains(v.DocumentId))
            .Where(v => _db.Documents.Any(d =>
                d.Id == v.DocumentId &&
                d.CurrentVersionNumber == v.VersionNumber))
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            page,
            pageSize,
            total,
            items = documents.Select(d => new
            {
                d.Id,
                d.Title,
                d.OwnerId,
                d.CurrentVersionNumber,
                approvalStatus =
                    d.ApprovalStatus.ToString(),
                d.CreatedAtUtc,

                processingStatus = currentVersions
                    .FirstOrDefault(v =>
                        v.DocumentId == d.Id &&
                        v.VersionNumber ==
                            d.CurrentVersionNumber)
                    ?.ProcessingStatus.ToString()
            })
        });
    }

    // 3. Document details

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var document = await _db.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (document == null ||
            !await _access.CanReadAsync(
                document,
                CurrentUserId,
                cancellationToken))
        {
            return NotFound();
        }

        var versions = await _db.DocumentVersions
            .AsNoTracking()
            .Where(x => x.DocumentId == id)
            .OrderByDescending(x => x.VersionNumber)
            .ToListAsync(cancellationToken);

        var response = new DocumentResponse
        {
            Id = document.Id,
            Title = document.Title,
            OwnerId = document.OwnerId,
            CurrentVersionNumber =
                document.CurrentVersionNumber,

            ApprovalStatus =
                document.ApprovalStatus.ToString(),

            CreatedAtUtc = document.CreatedAtUtc,

            Versions = versions.Select(MapVersion)
                .ToList()
        };

        return Ok(response);
    }

    // 4. Upload a new version

    [HttpPost("{id:guid}/versions")]
    [Authorize(Roles = Roles.Owner)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<IActionResult> UploadVersion(
        Guid id,
        [FromForm] UploadVersionRequest request,
        CancellationToken cancellationToken)
    {
        var document = await _db.Documents
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (document == null ||
            !await _access.CanUploadVersionAsync(
                document,
                CurrentUserId,
                cancellationToken))
        {
            return NotFound();
        }

        StoredFile storedFile;

        try
        {
            await using var stream =
                request.File.OpenReadStream();

            storedFile = await _storage.SaveAsync(
                stream,
                request.File.FileName,
                request.File.Length,
                cancellationToken);
        }
        catch (FileTooLargeException ex)
        {
            return StatusCode(413, new
            {
                message = ex.Message
            });
        }
        catch (FileValidationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }

        document.StartNewVersion();

        var version = new DocumentVersion(
            document.Id,
            document.CurrentVersionNumber,
            storedFile.OriginalFileName,
            storedFile.StoragePath,
            storedFile.ContentType,
            storedFile.FileSize);

        var outbox = CreateOutboxMessage(
            document.Id,
            version.Id);

        _db.DocumentVersions.Add(version);
        _db.OutboxMessages.Add(outbox);

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _storage.DeleteAsync(
                storedFile.StoragePath);

            return Conflict(new
            {
                message =
                    "Document was modified. Please retry."
            });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg &&
                  pg.SqlState ==
                    PostgresErrorCodes.UniqueViolation)
        {
            await _storage.DeleteAsync(
                storedFile.StoragePath);

            return Conflict(new
            {
                message =
                    "A conflicting version already exists."
            });
        }

        _logger.LogInformation(
            "Document {DocumentId} version {VersionId} " +
            "created. CorrelationId: {CorrelationId}",
            document.Id,
            version.Id,
            outbox.CorrelationId);

        return AcceptedAtAction(
            nameof(GetById),
            new { id = document.Id },
            new
            {
                documentId = document.Id,
                versionId = version.Id,
                versionNumber = version.VersionNumber,
                processingStatus = "Pending",
                approvalStatus = "Pending",
                correlationId = outbox.CorrelationId
            });
    }

    // 5. Query version processing status

    [HttpGet("{id:guid}/versions/{versionNumber:int}/status")]
    public async Task<IActionResult> GetVersionStatus(
        Guid id,
        int versionNumber,
        CancellationToken cancellationToken)
    {
        var document = await _db.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (document == null ||
            !await _access.CanReadAsync(
                document,
                CurrentUserId,
                cancellationToken))
        {
            return NotFound();
        }

        var version = await _db.DocumentVersions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.DocumentId == id &&
                     x.VersionNumber == versionNumber,
                cancellationToken);

        if (version == null)
            return NotFound();

        return Ok(MapVersion(version));
    }

    // 6. Download an accessible document version

    [HttpGet("{id:guid}/versions/{versionNumber:int}/download")]
    public async Task<IActionResult> Download(
        Guid id,
        int versionNumber,
        CancellationToken cancellationToken)
    {
        var document = await _db.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (document == null ||
            !await _access.CanReadAsync(
                document,
                CurrentUserId,
                cancellationToken))
        {
            return NotFound();
        }

        var version = await _db.DocumentVersions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.DocumentId == id &&
                     x.VersionNumber == versionNumber,
                cancellationToken);

        if (version == null)
            return NotFound();

        if (version.ProcessingStatus !=
            ProcessingStatus.Completed)
        {
            return Conflict(new
            {
                message =
                    "Document processing is not completed."
            });
        }

        try
        {
            var stream = _storage.OpenRead(
                version.StoragePath);

            Response.Headers["X-Content-Type-Options"] =
                "nosniff";

            Response.Headers["Cache-Control"] =
                "no-store";

            return File(
                stream,
                "application/octet-stream",
                version.OriginalFileName);
        }
        catch (FileNotFoundException)
        {
            _logger.LogError(
                "Stored file missing for version {VersionId}",
                version.Id);

            return Problem(
                title: "Document file is unavailable.",
                statusCode: 503);
        }
    }

    // Create an outbox message

    private OutboxMessage CreateOutboxMessage(
        Guid documentId,
        Guid versionId)
    {
        var message = new DocumentProcessingMessage
        {
            MessageId = Guid.NewGuid(),
            DocumentId = documentId,
            DocumentVersionId = versionId,

            CorrelationId =
                System.Diagnostics.Activity.Current?
                    .TraceId.ToString()
                ?? HttpContext.TraceIdentifier
        };

        return new OutboxMessage
        {
            Id = message.MessageId,
            MessageType = "DocumentProcessingRequested",
            Payload = JsonSerializer.Serialize(message),
            CorrelationId = message.CorrelationId,
            CreatedAtUtc = message.CreatedAtUtc
        };
    }

    // Map entity to safe response DTO

    private static DocumentVersionResponse MapVersion(
        DocumentVersion version)
    {
        return new DocumentVersionResponse
        {
            Id = version.Id,
            VersionNumber = version.VersionNumber,
            OriginalFileName = version.OriginalFileName,
            ContentType = version.ContentType,
            FileSize = version.FileSize,
            Sha256Hash = version.Sha256Hash,
            ProcessingStatus =
                version.ProcessingStatus.ToString(),
            RetryCount = version.RetryCount,
            CreatedAtUtc = version.CreatedAtUtc,
            ProcessedAtUtc = version.ProcessedAtUtc
        };
    }
}

