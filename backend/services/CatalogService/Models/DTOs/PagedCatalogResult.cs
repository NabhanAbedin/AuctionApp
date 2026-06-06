using CatalogService.Models.Entities;

namespace CatalogService.Models.DTOs;

public class PagedCatalogResult
{
    public List<CatalogItem> Items { get; set; } = [];
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}