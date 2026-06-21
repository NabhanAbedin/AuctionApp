using LiveAuctionService.Data;
using LiveAuctionService.Models;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace LiveAuctionService.Jobs;

public class CleanupJob : IJob
{
    private readonly LiveAuctionServiceContext _context;
    private readonly ILogger<CleanupJob> _logger;

    public CleanupJob(LiveAuctionServiceContext context, ILogger<CleanupJob> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Starting cleanup job at {Time}", DateTime.UtcNow);
        var cutoff = DateTime.UtcNow.AddMinutes(-5);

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
        
        _logger.LogInformation("Starting cleanup job finished");
    }
}