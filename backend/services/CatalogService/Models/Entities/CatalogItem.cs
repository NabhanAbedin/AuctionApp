using CatalogService.Models.Enums;

namespace CatalogService.Models.Entities;

public class CatalogItem
{
    public Guid Id { get; set; }
    public Guid HostId { get; set; }
    public string HostName { get; set; }
    
    public string ItemName { get; set; }
    public int StartingBid { get; set; }
    public int? HighestBid { get; set; }
    public Categories Category { get; set; }
    public DateTime PostedDate { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    
    public Guid? WinnerId { get; set; }
    public int Duration { get; set; } = 5;


}