using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LiveAuctionService.Hubs;

[Authorize]
public class AuctionsHub : Hub
{
    
}