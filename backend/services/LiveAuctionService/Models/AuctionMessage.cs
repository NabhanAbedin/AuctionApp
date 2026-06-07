namespace LiveAuctionService.Models;

public class AuctionMessage
{
    public Guid Id { get; set; }
    public Guid AuctionId { get; set; }
    public Guid UserId { get; set; }
    public string Username { get; set; }
    public string Content { get; set; }
    public DateTime CreatedAt { get; set; }
}