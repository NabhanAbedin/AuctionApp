using LiveAuctionService.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LiveAuctionService.Hubs;

[Authorize]
public class AuctionsHub : Hub
{
    private readonly ILiveBidRepository _bidRepository;
    private readonly ImessagesRepository _messagesRepository;

    public AuctionsHub(ILiveBidRepository bidRepository, ImessagesRepository messagesRepository)
    {
        _bidRepository = bidRepository;
        _messagesRepository = messagesRepository;
    }

    public async Task JoinRoom(string auctionId)
    {
        var userIdClaim = Context.User?.FindFirst("userId")?.Value;
        var username = Context.User?.Identity?.Name;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId) || string.IsNullOrEmpty(username))
        {
            await Clients.Caller.SendAsync("error", "Unauthorized");
            Context.Abort();
            return;
        }

        var auctionResult = await _bidRepository.GetByIdAsync(auctionId);
        if (!auctionResult.Success)
        {
            await Clients.Caller.SendAsync("error", "Auction not found");
            Context.Abort();
            return;
        }

        var auctionItem = auctionResult.Data;
        var now = DateTime.UtcNow;

        if (now < auctionItem.StartTime || now > auctionItem.EndTime)
        {
            await Clients.Caller.SendAsync("error", "Auction is not active");
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, $"auctionRoom:{auctionId}");

        await Clients.Caller.SendAsync("joinedRoom", new
        {
            AuctionId = auctionId,
            ServerTime = DateTime.UtcNow,
            CurrentBid = auctionItem.HighestBid ?? auctionItem.StartingBid
        });
    }

    public async Task PlaceBid(string auctionId, int amount)
    {
        var userIdClaim = Context.User?.FindFirst("userId")?.Value;
        var username = Context.User?.Identity?.Name;
        var token = Context.GetHttpContext()?.Request.Query["access_token"].ToString();
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId) || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(username))
        {
            await Clients.Caller.SendAsync("error", "Unauthorized");
            Context.Abort();
            return;
        }

        var parsedAuctionId = Guid.Parse(auctionId);
        var placeBidResult = await _bidRepository.UpdateCurrentBid(parsedAuctionId, userId, amount, token);

        if (!placeBidResult.Success)
        {
            await Clients.Caller.SendAsync("error", placeBidResult.Error);
            return;
        }

        await Clients.Group($"auctionRoom:{auctionId}").SendAsync("bidPlaced", new
        {
            UserId = userId,
            Username = username,
            Amount = amount,
            Timestamp = DateTime.UtcNow.ToString("o")
        });
    }

    public async Task SendMessage(string auctionId, string content)
    {
        var userIdClaim = Context.User?.FindFirst("userId")?.Value;
        var username = Context.User?.Identity?.Name;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId) || string.IsNullOrEmpty(username))
        {
            await Clients.Caller.SendAsync("error", "Unauthorized");
            Context.Abort();
            return;
        }

        if (content.Length > 150)
        {
            await Clients.Caller.SendAsync("error", "Message is too long");
            return;
        }
        
        await Clients.Group($"auctionRoom:{auctionId}").SendAsync("messageRecieved", new
        {
            UserId = userId,
            Username = username,
            Content = content,
            Timestamp = DateTime.UtcNow.ToString("o")
        });

        var parsedAuctionId = Guid.Parse(auctionId);
        await _messagesRepository.SaveMessageAsync(parsedAuctionId, userId, username, content);
    }
    
}