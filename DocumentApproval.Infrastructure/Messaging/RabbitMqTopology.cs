using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using RabbitMQ.Client;

namespace DocumentApproval.Infrastructure.Messaging;

public static class RabbitMqTopology
{
    public const string Exchange =
        "document.processing.exchange";

    public const string Queue =
        "document.processing.queue";

    public const string RoutingKey =
        "document.process";

    public const string DeadExchange =
        "document.processing.dead.exchange";

    public const string DeadQueue =
        "document.processing.dead.queue";

    public const string DeadRoutingKey =
        "document.failed";

    public static async Task DeclareAsync(
        IChannel channel,
        CancellationToken cancellationToken = default)
    {
        await channel.ExchangeDeclareAsync(
            exchange: Exchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: DeadExchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: DeadQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum"
            },
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: DeadQueue,
            exchange: DeadExchange,
            routingKey: DeadRoutingKey,
            cancellationToken: cancellationToken);

        var arguments = new Dictionary<string, object?>
        {
            ["x-queue-type"] = "quorum",

            ["x-dead-letter-exchange"] =
                DeadExchange,

            ["x-dead-letter-routing-key"] =
                DeadRoutingKey,

            ["x-dead-letter-strategy"] =
                "at-least-once",

            ["x-overflow"] =
                "reject-publish",

            ["x-delivery-limit"] = -1
        };

        await channel.QueueDeclareAsync(
            queue: Queue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: arguments,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: Queue,
            exchange: Exchange,
            routingKey: RoutingKey,
            cancellationToken: cancellationToken);
    }
}
