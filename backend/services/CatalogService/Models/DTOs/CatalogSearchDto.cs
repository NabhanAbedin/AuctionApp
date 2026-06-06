using CatalogService.Models.Enums;

namespace CatalogService.Models.DTOs;

public class CatalogSearchDto
{
    public string? Title { get; set; }
    public DateTime? StartTime { get; set; }
    public Categories? Category { get; set; }
    
    private int _Page = 1;

    public int Page
    {
        get => _Page;
        set => _Page = value < 1 ? 1 : value;
    }
    private int _pageSize = 20;
    public int PageSize 
    { 
        get => _pageSize;
        set => _pageSize = value > 60 ? 60 : value;
    }
}