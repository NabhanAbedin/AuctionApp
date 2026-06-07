using LiveAuctionService.Common;
using LiveAuctionService.Data;
using LiveAuctionService.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LiveAuctionService.Repositories.Implementations;

public class LiveBidRepository : ILiveBidRepository
{
    private readonly LiveAuctionServiceContext _context;
    private readonly IHttpClientFactory _httpClientFactory;

    public LiveBidRepository(LiveAuctionServiceContext context, IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<Result<bool>> UpdateCurrentBid(Guid auctionId, Guid userId, int amount, string token)
    {
        var client = _httpClientFactory.CreateClient("financial");
        client.DefaultRequestHeaders.Add("Authorization", token);

        var response = await client.GetAsync("/api/finances/live-auctions");
        if (!response.IsSuccessStatusCode) return Result<bool>.Fail("Could not retrieve user balance");
        
        var currencyAmount = await response.Content.ReadFromJsonAsync<int>();
        if (currencyAmount < amount) return Result<bool>.Fail("Insufficient funds");


        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var auctionItem = await _context.LiveAuctions
                .FromSqlRaw("SELECT * FROM LiveAuctions WITH (UPDLOCK, ROWLOCK) WHERE AuctionID = {0}",
                    auctionId)
                .FirstOrDefaultAsync();
            if (auctionItem == null) return Result<bool>.Fail("item does not exist");

            var currentHighest = auctionItem.HighestBid ?? auctionItem.StartingBid;
            if (currentHighest >= amount) return Result<bool>.Fail("The bid you placed does not exceed the current highest bid");

            auctionItem.HighestBid = amount;
            auctionItem.CurrentWinnerId = userId;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            
            return Result<bool>.Ok(true);

        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
        
    }
}