using LiveAuctionService.Common;
using LiveAuctionService.Data;
using LiveAuctionService.Models;
using LiveAuctionService.Repositories.Interfaces;

namespace LiveAuctionService.Repositories.Implementations;

public class MessagesRepository : ImessagesRepository
{
    private readonly LiveAuctionServiceContext _context;

    public MessagesRepository(LiveAuctionServiceContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> SaveMessageAsync(Guid auctionId, Guid userId, string username, string content)
    {
        if (content.Length > 150) return Result<bool>.Fail("Message is too long");

        var newMessage = new AuctionMessage
        {
            AuctionId = auctionId,
            UserId = userId,
            Username = username,
            Content = content,
            CreatedAt = DateTime.UtcNow
        };

        _context.AuctionMessages.Add(newMessage);
        await _context.SaveChangesAsync();
        
        return Result<bool>.Ok(true);
    }
}