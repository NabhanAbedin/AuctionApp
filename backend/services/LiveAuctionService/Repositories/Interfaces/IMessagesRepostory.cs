using LiveAuctionService.Common;

namespace LiveAuctionService.Repositories.Interfaces;

public interface ImessagesRepository
{
    public Task<Result<bool>> SaveMessageAsync(Guid auctionId, Guid userId, string username, string content);
}