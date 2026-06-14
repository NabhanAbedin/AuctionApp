using LiveAuctionService.Data;
using LiveAuctionService.Models;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace LiveAuctionService.Jobs;

public class CleanupJob : IJob
{
    private readonly LiveAuctionServiceContext _context;

    public CleanupJob(LiveAuctionServiceContext context)
    {
        _context = context;
    }
    
    public async Task Execute(IJobExecutionContext context)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-20);

        var staleAuctions = await _context.LiveAuctions
            .Where(a => a.Status == AuctionState.PendingCleanup && a.UpdatedAt <= cutoff)
            .ToListAsync();

        if (!staleAuctions.Any()) return;

        var auctionIds = staleAuctions.Select(a => a.AuctionId).ToList();

        var messages = await _context.AuctionMessages
            .Where(m => auctionIds.Contains(m.AuctionId))
            .ToListAsync();

        _context.AuctionMessages.RemoveRange(messages);
        _context.LiveAuctions.RemoveRange(staleAuctions);

        await _context.SaveChangesAsync();
    }
}