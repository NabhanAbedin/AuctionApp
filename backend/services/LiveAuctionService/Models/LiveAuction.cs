namespace LiveAuctionService.Models;

public enum AuctionState
{
    Waiting,
    PendingCleanup,
    Closed,
}

public class LiveAuction
{
    public Guid Id { get; set; }
    public Guid AuctionId { get; set; }
    public Guid HostId { get; set; }
    public int StartingBid { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    
    public Guid? CurrentWinnerId { get; set; }
    public int? HighestBid { get; set; }

    public AuctionState Status { get; set; } = AuctionState.Waiting;
    public DateTime? UpdatedAt { get; set; }
}