using System.Text.Json;
using LiveAuctionService.Data;
using LiveAuctionService.Messaging.Events;
using LiveAuctionService.Models;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace LiveAuctionService.Messaging.Consumers;

public class NewItemConsumer : BackgroundService
{
    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private IChannel _channel;

    public NewItemConsumer(IConnection connection, IServiceScopeFactory scopeFactory)
    {
        _connection = connection;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = await _connection.CreateChannelAsync();
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);
        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.ReceivedAsync += async (EventResetMode, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = JsonSerializer.Deserialize<NewItemEvent>(body);

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LiveAuctionServiceContext>();

                var itemExists = await context.LiveAuctions.FirstOrDefaultAsync(i => i.AuctionId == message.BidId);

                if (itemExists != null)
                {
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                };

                var liveAuction = new LiveAuction
                {
                    Id = Guid.NewGuid(),
                    AuctionId = message.BidId,
                    HostId = message.HostId,
                    StartingBid = message.StartingBid,
                    StartTime = DateTime.SpecifyKind(message.StartTime, DateTimeKind.Utc),
                    EndTime = DateTime.SpecifyKind(message.EndTime, DateTimeKind.Utc),
                    CurrentWinnerId = null,
                    HighestBid = null,
                    UpdatedAt = null,
                };

                context.LiveAuctions.Add(liveAuction);
                await context.SaveChangesAsync();

                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);

            }
            catch (Exception e)
            {
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };
        
        await _channel.BasicConsumeAsync(
            queue: "catalog-items.live-auctions",
            autoAck: false,
            consumer: consumer
        );

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _channel.CloseAsync();
        await base.StopAsync(cancellationToken);
    }
}