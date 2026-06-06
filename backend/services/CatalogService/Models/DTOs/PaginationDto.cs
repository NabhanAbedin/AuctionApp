namespace CatalogService.Models.DTOs;

public class PaginationDto
{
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