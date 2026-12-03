
using System.Text.Json;
using DocumentApproval.Application.Exceptions;
using DocumentApproval.Application.Interfaces;
using DocumentApproval.Application.Messages;
using DocumentApproval.Domain.Entities;
using DocumentApproval.Domain.Enums;
using DocumentApproval.Infrastructure.Messaging;
using DocumentApproval.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace DocumentApproval.Worker;

public class Worker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<Worker> _logger;

    private readonly RabbitMqSettings _settings;

    public Worker(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqSettings> settings,
        ILogger<Worker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await Task.Yield();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Worker connection or processing failed. " +
                    "ErrorType: {ErrorType}",
                    ex.GetType().Name);

                await Task.Delay(
                    TimeSpan.FromSeconds(5),
                    stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(
        CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _settings.HostName,
            Port = _settings.Port,
            UserName = _settings.UserName,
            Password = _settings.Password,
            VirtualHost = _settings.VirtualHost,

            AutomaticRecoveryEnabled = false
        };

        await using var connection =
            await factory.CreateConnectionAsync(
                cancellationToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        await RabbitMqTopology.DeclareAsync(
            channel,
            cancellationToken);

        _logger.LogInformation(
           "Worker connected to RabbitMQ. " +
           "Machine: {MachineName}, ProcessId: {ProcessId}",
           Environment.MachineName,
           Environment.ProcessId);

        while (!cancellationToken.IsCancellationRequested)
        {
            var delivery = await channel.BasicGetAsync(
                queue: RabbitMqTopology.Queue,
                autoAck: false,
                cancellationToken: cancellationToken);

            if (delivery == null)
            {
                await Task.Delay(
                    TimeSpan.FromMilliseconds(500),
                    cancellationToken);

                continue;
            }

            DocumentProcessingMessage? message;

            try
            {
                message = JsonSerializer
                    .Deserialize<DocumentProcessingMessage>(
                        delivery.Body.Span);
            }
            catch (JsonException)
            {
                message = null;
            }

            if (message == null ||
                message.MessageId == Guid.Empty ||
                message.DocumentId == Guid.Empty ||
                message.DocumentVersionId == Guid.Empty ||
                string.IsNullOrWhiteSpace(
                    message.CorrelationId) ||
                message.CorrelationId.Length > 200)
            {
                _logger.LogWarning(
                    "Invalid processing message rejected.");

                await channel.BasicRejectAsync(
                    delivery.DeliveryTag,
                    requeue: false,
                    cancellationToken: cancellationToken);

                continue;
            }

            using var logScope = _logger.BeginScope(
                new Dictionary<string, object>
                {
                    ["MessageId"] = message.MessageId,

                    ["DocumentId"] = message.DocumentId,

                    ["VersionId"] =
                        message.DocumentVersionId,

                    ["CorrelationId"] =
                        message.CorrelationId,

                   ["WorkerProcessId"] = Environment.ProcessId,
                });

            _logger.LogInformation(
                "Processing message received. " +
                "VersionId: {VersionId}, " +
                "CorrelationId: {CorrelationId}",
                message.DocumentVersionId,
                message.CorrelationId);

            var result = await ProcessMessageAsync(
                message,
                cancellationToken);

            switch (result)
            {
                case ProcessingResult.Success:

                    await channel.BasicAckAsync(
                        deliveryTag: delivery.DeliveryTag,
                        multiple: false,
                        cancellationToken: cancellationToken);

                    break;

                case ProcessingResult.Retry:

                    await Task.Delay(
                        TimeSpan.FromSeconds(2),
                        cancellationToken);

                    await channel.BasicNackAsync(
                        deliveryTag: delivery.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        cancellationToken: cancellationToken);

                    break;

                case ProcessingResult.DeadLetter:

                    await channel.BasicRejectAsync(
                        deliveryTag: delivery.DeliveryTag,
                        requeue: false,
                        cancellationToken: cancellationToken);

                    break;
            }
        }
    }

    private async Task<ProcessingResult> ProcessMessageAsync(
        DocumentProcessingMessage message,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var processor = scope.ServiceProvider
            .GetRequiredService<IDocumentProcessor>();

        await db.Database.OpenConnectionAsync(
            cancellationToken);

        bool lockAcquired = false;

        try
        {
            
            await ExecuteLockCommandAsync(
                db,
                message.DocumentVersionId,
                acquire: true,
                cancellationToken);

            lockAcquired = true;

            var version = await db.DocumentVersions
                .FirstOrDefaultAsync(
                    x => x.Id == message.DocumentVersionId &&
                         x.DocumentId == message.DocumentId,
                    cancellationToken);

            if (version == null)
            {
                _logger.LogWarning(
                    "Document version does not exist.");

                return ProcessingResult.DeadLetter;
            }

            if (version.ProcessingStatus ==
                ProcessingStatus.Completed)
            {
                _logger.LogInformation(
                    "Duplicate message ignored. " +
                    "VersionId: {VersionId}",
                    version.Id);

                return ProcessingResult.Success;
            }

            if (version.ProcessingStatus ==
                ProcessingStatus.Failed)
            {
                if (version.RetryCount >= 3)
                {
                    return ProcessingResult.DeadLetter;
                }

                version.MarkForRetry();
            }

            if (version.ProcessingStatus ==
                ProcessingStatus.Processing)
            {
                version.RecoverInterruptedProcessing();

                _logger.LogWarning(
                    "Interrupted processing recovered.");
            }

            version.MarkAsProcessing();

        
            await db.SaveChangesAsync(cancellationToken);

            int attemptNumber = version.RetryCount + 1;

            DocumentApproval.Application.Models
                .DocumentMetadata metadata;

            try
            {
                metadata = await processor.ProcessAsync(
                    version,
                    cancellationToken);
            }
            catch (Exception ex)
                when (ex is FileValidationException
                    or IOException
                    or UnauthorizedAccessException)
            {
                string errorCode =
                    ex is FileValidationException
                        ? "INVALID_DOCUMENT_CONTENT"
                        : "STORAGE_ACCESS_FAILED";

                version.MarkAsFailed(errorCode);

                db.ProcessingAttempts.Add(
                    new ProcessingAttempt(
                        version.Id,
                        message.MessageId,
                        attemptNumber,
                        false,
                        errorCode,
                        message.CorrelationId));

                
                await db.SaveChangesAsync(
                    cancellationToken);

                _logger.LogWarning(
                    "Document processing failed. " +
                    "VersionId: {VersionId}, " +
                    "Attempt: {Attempt}, " +
                    "ErrorCode: {ErrorCode}, " +
                    "CorrelationId: {CorrelationId}",
                    version.Id,
                    attemptNumber,
                    errorCode,
                    message.CorrelationId);

                return version.RetryCount >= 3
                    ? ProcessingResult.DeadLetter
                    : ProcessingResult.Retry;
            }

            version.MarkAsCompleted(
                metadata.Sha256Hash,
                metadata.ContentType,
                metadata.FileSize);

            db.ProcessingAttempts.Add(
                new ProcessingAttempt(
                    version.Id,
                    message.MessageId,
                    attemptNumber,
                    true,
                    null,
                    message.CorrelationId));

            
            await db.SaveChangesAsync(
                cancellationToken);

            _logger.LogInformation(
                "Document processing completed. " +
                "VersionId: {VersionId}, " +
                "Attempt: {Attempt}, " +
                "CorrelationId: {CorrelationId}",
                version.Id,
                attemptNumber,
                message.CorrelationId);

            return ProcessingResult.Success;
        }
        finally
        {
            try
            {
                if (lockAcquired)
                {
                    using var timeout =
                        new CancellationTokenSource(
                            TimeSpan.FromSeconds(5));

                    await ExecuteLockCommandAsync(
                        db,
                        message.DocumentVersionId,
                        acquire: false,
                        timeout.Token);
                }
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }
    }

    private static async Task ExecuteLockCommandAsync(
        ApplicationDbContext db,
        Guid versionId,
        bool acquire,
        CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();

        await using var command =
            connection.CreateCommand();

        command.CommandText = acquire
            ? """
              SELECT pg_advisory_lock(
                  hashtextextended(@version_id, 0))
              """
            : """
              SELECT pg_advisory_unlock(
                  hashtextextended(@version_id, 0))
              """;

        var parameter = command.CreateParameter();

        parameter.ParameterName = "version_id";

        parameter.Value = versionId.ToString("D");

        command.Parameters.Add(parameter);

        await command.ExecuteScalarAsync(
            cancellationToken);
    }

    private enum ProcessingResult
    {
        Success,
        Retry,
        DeadLetter
    }
}

