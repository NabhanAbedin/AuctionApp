using System.Text.Json;
using AuthService.Messaging.Events;
using RabbitMQ.Client;

namespace AuthService.Messaging.Publishers;

public class NewUserEventPublisher : INewUserEventPublisher
{
    private readonly IConnection _connection;

    public NewUserEventPublisher(IConnection connection)
    {
        _connection = connection;
    }
    
    public async Task PublishNewUserAsync(NewUserEvent userEvent)
    {
        using var channel = await _connection.CreateChannelAsync();
        var body = JsonSerializer.SerializeToUtf8Bytes(userEvent);

        var props = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = Guid.NewGuid().ToString(),
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        };

        await channel.BasicPublishAsync(
            exchange: "users",
            routingKey: "users.created.finances",
            mandatory: false,
            basicProperties: props,
            body: body
        );


    }
}