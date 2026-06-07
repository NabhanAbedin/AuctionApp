using LiveAuctionService.Data;
using Quartz;

namespace LiveAuctionService.Jobs;

public class CleanupJob : IJob
{
    private readonly LiveAuctionServiceContext _context;

    public CleanupJob(LiveAuctionServiceContext context)
    {
        _context = context;
    }
    
    public Task Execute(IJobExecutionContext context)
    {
        throw new NotImplementedException();
    }
}