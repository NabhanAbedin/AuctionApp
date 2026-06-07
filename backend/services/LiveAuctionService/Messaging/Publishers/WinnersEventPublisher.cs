using LiveAuctionService.Messaging.Events;
using System.Text.Json;
using RabbitMQ.Client;

namespace LiveAuctionService.Messaging.Publishers;

public class WinnersEventPublisher : IWinnersEventPublisher
{
    private readonly IConnection _connection;

    public WinnersEventPublisher(IConnection connection)
    {
        _connection = connection;
    }

    public async Task PublishToCatalogAsync(WinnersAuctionEvent winnersAuctionEvent)
    {
        using var channel = await _connection.CreateChannelAsync();
        var body = JsonSerializer.SerializeToUtf8Bytes(winnersAuctionEvent);

        var props = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = Guid.NewGuid().ToString(),
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        };

        await channel.BasicPublishAsync(
            exchange: "winners",
            routingKey: "winners.update.catalog",
            mandatory: false,
            basicProperties: props,
            body: body
        );
    }

    public async Task PublishToFinanceAsync(WinnersFinancesEvent winnersFinancesEvent)
    {
        using var channel = await _connection.CreateChannelAsync();
        var body = JsonSerializer.SerializeToUtf8Bytes(winnersFinancesEvent);

        var props = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = Guid.NewGuid().ToString(),
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        };

        await channel.BasicPublishAsync(
            exchange: "winners",
            routingKey: "winners.update.finances",
            mandatory: false,
            basicProperties: props,
            body: body
        );
    }
}