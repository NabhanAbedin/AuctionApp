using LiveAuctionService.Data;
using LiveAuctionService.Messaging.Publishers;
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
    
    public Task Execute(IJobExecutionContext context)
    {
        throw new NotImplementedException();
    }
}