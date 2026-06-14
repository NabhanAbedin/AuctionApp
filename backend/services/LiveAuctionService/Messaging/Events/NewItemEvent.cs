namespace LiveAuctionService.Messaging.Events;

public class NewItemEvent
{
    public Guid BidId { get; set; }
    public Guid HostId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int StartingBid { get; set; }
}