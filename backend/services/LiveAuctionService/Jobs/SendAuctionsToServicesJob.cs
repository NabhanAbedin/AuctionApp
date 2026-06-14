using LiveAuctionService.Data;
using LiveAuctionService.Messaging.Events;
using LiveAuctionService.Messaging.Publishers;
using LiveAuctionService.Models;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace LiveAuctionService.Jobs;

public class SendAuctionsToServicesJob : IJob
{
    private readonly LiveAuctionServiceContext _context;
    private readonly IWinnersEventPublisher _winnersEventPublisher;

    public SendAuctionsToServicesJob(LiveAuctionServiceContext context, IWinnersEventPublisher winnersEventPublisher)
    {
        _context = context;
        _winnersEventPublisher = winnersEventPublisher;
    }
    
    public async Task Execute(IJobExecutionContext context)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-10);

        var readyAuctions = await _context.LiveAuctions
            .Where(a => a.Status == AuctionState.Waiting && a.EndTime <= cutoff)
            .ToListAsync();

        foreach (var auction in readyAuctions)
        {
            if (auction.CurrentWinnerId == null || auction.HighestBid == null)
            {
                auction.Status = AuctionState.Closed;
                continue;
            }

            var catalogEvent = new WinnersAuctionEvent
            {
                AuctionId = auction.AuctionId,
                WinnerId = auction.CurrentWinnerId.Value,
                HighestBid = auction.HighestBid.Value
            };

            var financeEvent = new WinnersFinancesEvent
            {
                UserId = auction.CurrentWinnerId.Value,
                AuctionHostId = auction.HostId,
                Amount = auction.HighestBid.Value
            };

            await _winnersEventPublisher.PublishToCatalogAsync(catalogEvent);
            await _winnersEventPublisher.PublishToFinanceAsync(financeEvent);

            auction.Status = AuctionState.PendingCleanup;
            auction.UpdatedAt = DateTime.UtcNow;
        }
    }
}