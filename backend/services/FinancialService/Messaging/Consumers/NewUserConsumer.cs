using System.Text.Json;
using FinancialService.Data;
using FinancialService.Messaging.Events;
using FinancialService.Models.Entities;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FinancialService.Messaging.Consumers;

public class NewUserConsumer : BackgroundService
{
    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private IChannel _channel;

    public NewUserConsumer(IConnection connection, IServiceScopeFactory scopeFactory)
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
                var message = JsonSerializer.Deserialize<NewUserEvent>(body);

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<FinancialServiceContext>();

                var userExists = await context.UserBalances.FirstOrDefaultAsync(u => u.UserId == message.UserId);

                if (userExists != null)
                {
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                }

                var userBalance = new UserBalance
                {
                    Id = Guid.NewGuid(),
                    UserId = message.UserId,
                    Username = message.Username,
                    Balance = 0,
                    CreatedAt = message.CreatedAt,
                    UpdatedAt = DateTime.UtcNow
                };

                context.UserBalances.Add(userBalance);
                await context.SaveChangesAsync();

                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception e)
            {
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        await _channel.BasicConsumeAsync(
            queue: "users.finances",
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