using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text;
using DocumentApproval.Application.Interfaces;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
//TEKRAR BAK !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
namespace DocumentApproval.Infrastructure.Messaging;

public class RabbitMqPublisher :
    IMessagePublisher, IAsyncDisposable
{
    private readonly ConnectionFactory _factory;

    private readonly SemaphoreSlim _gate = new(1, 1);

    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqPublisher(
        IOptions<RabbitMqSettings> options)
    {
        var settings = options.Value;

        _factory = new ConnectionFactory
        {
            HostName = settings.HostName,
            Port = settings.Port,
            UserName = settings.UserName,
            Password = settings.Password,
            VirtualHost = settings.VirtualHost,

            AutomaticRecoveryEnabled = false
        };
    }

    public async Task PublishAsync(
        Guid messageId,
        string payload,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            await EnsureChannelAsync(cancellationToken);

            var body = Encoding.UTF8.GetBytes(payload);

            var properties = new BasicProperties
            {
                Persistent = true,

                ContentType = "application/json",

                MessageId = messageId.ToString(),

                CorrelationId = correlationId,

                Type = "DocumentProcessingRequested"
            };

            await _channel!.BasicPublishAsync(
                exchange: RabbitMqTopology.Exchange,
                routingKey: RabbitMqTopology.RoutingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);
        }
        catch
        {
            await ResetAsync();
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EnsureChannelAsync(
        CancellationToken cancellationToken)
    {
        if (_connection?.IsOpen == true &&
            _channel?.IsOpen == true)
        {
            return;
        }

        await ResetAsync();

        _connection =
            await _factory.CreateConnectionAsync(
                cancellationToken);

        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        _channel = await _connection.CreateChannelAsync(
            options,
            cancellationToken);

        await RabbitMqTopology.DeclareAsync(
            _channel,
            cancellationToken);
    }

    private async Task ResetAsync()
    {
        var channel = _channel;
        var connection = _connection;

        _channel = null;
        _connection = null;

        if (channel != null)
        {
            try
            {
                await channel.DisposeAsync();
            }
            catch
            {
                // Broken connection cleanup.
            }
        }

        if (connection != null)
        {
            try
            {
                await connection.DisposeAsync();
            }
            catch
            {
                // Broken connection cleanup.
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await ResetAsync();
        _gate.Dispose();
    }
}

