namespace LiveAuctionService.Messaging.Events;

public class WinnersAuctionEvent
{
    public Guid AuctionId { get; set; }
    public Guid WinnerId { get; set; }
    public int HighestBid { get; set; }
}