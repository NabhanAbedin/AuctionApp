using LiveAuctionService.Common;
using LiveAuctionService.Models;

namespace LiveAuctionService.Repositories.Interfaces;

public interface ILiveBidRepository
{
    public Task<Result<bool>> UpdateCurrentBid(Guid auctionId, Guid userId, int amount, string token);
    public Task<Result<LiveAuction>> GetByIdAsync(string auctionId);
}