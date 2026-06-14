using System.Text.Json;
using FinancialService.Common;
using FinancialService.Data;
using FinancialService.Messaging.Events;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FinancialService.Messaging.Consumers;

public class WinnersFinancesConsumer : BackgroundService
{
    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private IChannel _channel;

    public WinnersFinancesConsumer(IConnection connection, IServiceScopeFactory scopeFactory)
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
                var message = JsonSerializer.Deserialize<WinnersFinancesEvent>(body);

                var result = await this.UpdateFinancesTransactionAsync(message);
                if (!result.Success)
                {
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                }

                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);

            }
            catch (Exception e)
            {
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };
        
        await _channel.BasicConsumeAsync(
            queue: "winners.finances",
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

    private async Task<Result<bool>> UpdateFinancesTransactionAsync(WinnersFinancesEvent message)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FinancialServiceContext>();


        using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var winner = await context.UserBalances.FirstOrDefaultAsync(u => u.UserId == message.UserId);
            if (winner == null) return Result<bool>.Fail("winner does not exist");

            var host = await context.UserBalances.FirstOrDefaultAsync(u => u.UserId == message.AuctionHostId);
            if (host == null) return Result<bool>.Fail("host does not exist");

            winner.Balance -= message.Amount;
            host.Balance += message.Amount;

            await context.SaveChangesAsync();
            return Result<bool>.Ok(true);

        }
        catch (Exception e)
        {
           await transaction.RollbackAsync();
           throw;
        }
    }
}