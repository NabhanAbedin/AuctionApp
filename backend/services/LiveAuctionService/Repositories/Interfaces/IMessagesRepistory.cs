using LiveAuctionService.Common;

namespace LiveAuctionService.Repositories.Interfaces;

public interface IMessagesRepistory
{
    public Task<Result<bool>> SaveMessageAsync(Guid auctionId, Guid userId, string content);
}