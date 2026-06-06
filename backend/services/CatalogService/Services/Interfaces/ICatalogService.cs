using CatalogService.Common;
using CatalogService.Models.DTOs;
using CatalogService.Models.Entities;

namespace CatalogService.Services.Interfaces;

public interface ICatalogService
{
    public Task<Result<PagedCatalogResult>> GetCatalog(PaginationDto paginationDto);
    
    public Task<Result<PagedCatalogResult>> SearchCatalog(CatalogSearchDto searchRequest);
    public Task<Result<CatalogItem>> GetItemById(Guid id);
    public Task<Result<Guid>> CreateCatalogItem(CatalogCreateDto creationInfo, Guid userId, string username);
    public Task<Result<bool>> DeleteCatalogItem(Guid itemId, Guid userId);
}