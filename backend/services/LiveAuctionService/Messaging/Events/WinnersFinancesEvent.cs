namespace LiveAuctionService.Messaging.Events;

public class WinnersFinancesEvent
{
    public Guid UserId { get; set; }
    public Guid AuctionHostId { get; set; }
    public int Amount { get; set; }
}