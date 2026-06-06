using CatalogService.Models.Enums;

namespace CatalogService.Models.DTOs;

public class CatalogCreateDto
{
    public string ItemName { get; set; }
    public int StartingBid { get; set; }
    public Categories Category { get; set; }
    public DateTime StartTime { get; set; }
    
    public int Duration { get; set; } = 5;
}