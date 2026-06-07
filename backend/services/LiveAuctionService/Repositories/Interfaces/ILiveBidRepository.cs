using LiveAuctionService.Common;

namespace LiveAuctionService.Repositories.Interfaces;

public interface ILiveBidRepository
{
    public Task<Result<bool>> UpdateCurrentBid(Guid auctionId, Guid userId, int amount, string token);
}