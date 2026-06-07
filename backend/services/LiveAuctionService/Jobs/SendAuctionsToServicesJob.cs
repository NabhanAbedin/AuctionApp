using LiveAuctionService.Data;
using Quartz;

namespace LiveAuctionService.Jobs;

public class SendAuctionsToServicesJob : IJob
{
    private readonly LiveAuctionServiceContext _context;

    public SendAuctionsToServicesJob(LiveAuctionServiceContext context)
    {
        _context = context;
    }
    
    public Task Execute(IJobExecutionContext context)
    {
        throw new NotImplementedException();
    }
}