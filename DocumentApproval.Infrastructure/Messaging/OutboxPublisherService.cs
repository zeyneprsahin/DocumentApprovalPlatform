using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DocumentApproval.Application.Interfaces;
using DocumentApproval.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DocumentApproval.Infrastructure.Messaging;

public class OutboxPublisherService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly IMessagePublisher _publisher;

    private readonly ILogger<OutboxPublisherService> _logger;

    public OutboxPublisherService(
        IServiceScopeFactory scopeFactory,
        IMessagePublisher publisher,
        ILogger<OutboxPublisherService> logger)
    {
        _scopeFactory = scopeFactory;
        _publisher = publisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        
        await Task.Yield();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var found = await PublishNextAsync(
                    stoppingToken);

                await Task.Delay(
                    found ? 100 : 2000,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Outbox polling failed. ErrorType: {ErrorType}",
                    ex.GetType().Name);

                await Task.Delay(
                    TimeSpan.FromSeconds(5),
                    stoppingToken);
            }
        }
    }

    private async Task<bool> PublishNextAsync(
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                cancellationToken);

        var messages = await db.OutboxMessages
            .FromSqlRaw(
                """
                SELECT *
                FROM "OutboxMessages"
                WHERE "PublishedAtUtc" IS NULL
                ORDER BY "Attempts", "CreatedAtUtc"
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        var message = messages.SingleOrDefault();

        if (message == null)
        {
            await transaction.CommitAsync(
                cancellationToken);

            return false;
        }

        message.Attempts++;

        try
        {
            using var timeout =
                CancellationTokenSource
                    .CreateLinkedTokenSource(
                        cancellationToken);

            timeout.CancelAfter(
                TimeSpan.FromSeconds(15));

            await _publisher.PublishAsync(
                message.Id,
                message.Payload,
                message.CorrelationId,
                timeout.Token);

            message.PublishedAtUtc = DateTime.UtcNow;

            message.LastError = null;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            message.LastError = ex.GetType().Name;

            await db.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            _logger.LogWarning(
                "Outbox publish failed. " +
                "MessageId: {MessageId}, " +
                "Attempt: {Attempt}, " +
                "CorrelationId: {CorrelationId}",
                message.Id,
                message.Attempts,
                message.CorrelationId);

            await Task.Delay(
                TimeSpan.FromSeconds(5),
                cancellationToken);

            return true;
        }

        await db.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        _logger.LogInformation(
            "Outbox message published. " +
            "MessageId: {MessageId}, " +
            "CorrelationId: {CorrelationId}",
            message.Id,
            message.CorrelationId);

        return true;
    }
}
