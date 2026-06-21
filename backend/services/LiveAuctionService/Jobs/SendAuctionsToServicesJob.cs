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
    private readonly ILogger<SendAuctionsToServicesJob> _logger;

    public SendAuctionsToServicesJob(LiveAuctionServiceContext context, IWinnersEventPublisher winnersEventPublisher, ILogger<SendAuctionsToServicesJob> logger)
    {
        _context = context;
        _winnersEventPublisher = winnersEventPublisher;
        _logger = logger;
    }
    
    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Send auctions job starting at {Time}", DateTime.UtcNow);
        
        var cutoff = DateTime.UtcNow.AddMinutes(-5);

        var readyAuctions = await _context.LiveAuctions
            .Where(a => a.Status == AuctionState.Waiting && a.EndTime <= cutoff)
            .ToListAsync();

        if (readyAuctions.Count == 0) _logger.LogInformation("No auctions ready at {Time}", DateTime.UtcNow);
        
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

            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Send auctions job finished");
        }
    }
}