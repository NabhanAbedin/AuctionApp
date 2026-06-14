using System.Text.Json;
using CatalogService.Messaging.Events;
using RabbitMQ.Client;

namespace CatalogService.Messaging.Publishers;

public class NewCatalogEventPublisher : INewCatalogEventPublisher
{
    private readonly IConnection _connection;

    public NewCatalogEventPublisher(IConnection connection)
    {
        _connection = connection;
    }

    public async Task PublishToLiveAuctionsAsync(NewItemEvent newItemEvent)
    {
        using var channel = await _connection.CreateChannelAsync();
        var body = JsonSerializer.SerializeToUtf8Bytes(newItemEvent);

        var props = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = Guid.NewGuid().ToString(),
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        };

        await channel.BasicPublishAsync(
            exchange: "catalog-items",
            routingKey: "catalog-items.insert",
            mandatory: false,
            basicProperties: props,
            body: body
        );
    }
}