using CatalogService.Common;
using CatalogService.Data;
using CatalogService.Messaging.Events;
using CatalogService.Messaging.Publishers;
using CatalogService.Models.DTOs;
using CatalogService.Models.Entities;
using CatalogService.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Services.Implementations;

public class CatalogsService : ICatalogService
{
    private readonly CatalogServiceContext _context;
    private readonly INewCatalogEventPublisher _catalogEventPublisher;

    public CatalogsService(CatalogServiceContext context, INewCatalogEventPublisher catalogEventPublisher)
    {
        _context = context;
        _catalogEventPublisher = catalogEventPublisher;

    }
    
    public async Task<Result<PagedCatalogResult>> GetCatalog(PaginationDto paginationDto)
    {
        var query = _context.CatalogItems.AsQueryable();

        var total = await query.CountAsync();

        var items = await query
            .Skip((paginationDto.Page - 1) * paginationDto.PageSize)
            .Take(paginationDto.PageSize)
            .ToListAsync();

        return Result<PagedCatalogResult>.Ok(new PagedCatalogResult
        {
            Items = items,
            Page = 1,
            PageSize = 20,
            Total = total
        });
    }

    public async Task<Result<PagedCatalogResult>> SearchCatalog(CatalogSearchDto searchRequest)
    {
        var catalogQuery = _context.CatalogItems
            .AsQueryable();

        if (!string.IsNullOrEmpty(searchRequest.Title))
        {
            catalogQuery = catalogQuery.Where(c => EF.Functions.ILike(c.ItemName, $"%{searchRequest.Title}%"));
        }

        if (searchRequest.StartTime.HasValue)
        {
            catalogQuery = catalogQuery.Where(c => c.StartTime >= searchRequest.StartTime.Value);
        }

        if (searchRequest.Category.HasValue)
        {
            catalogQuery = catalogQuery.Where(c => c.Category == searchRequest.Category);
        }

        var total = await catalogQuery.CountAsync();

        var items = await catalogQuery
            .Skip((searchRequest.Page - 1) * searchRequest.PageSize)
            .Take(searchRequest.PageSize)
            .ToListAsync();
        
        return Result<PagedCatalogResult>.Ok(new PagedCatalogResult
        {
            Items = items,
            Page = searchRequest.Page,
            PageSize = searchRequest.PageSize,
            Total = total
        });
    }

    public async Task<Result<CatalogItem>> GetItemById(Guid id)
    {
        var item = await _context.CatalogItems.FirstOrDefaultAsync(c => c.Id == id);
        if (item == null) return Result<CatalogItem>.Fail("Item does not exist");
        
        return Result<CatalogItem>.Ok(item);
    }

    public async Task<Result<Guid>> CreateCatalogItem(CatalogCreateDto creationInfo, Guid userId, string username)
    {
        var newCatlogItem = new CatalogItem
        {
            HostId = userId,
            HostName = username,
            ItemName = creationInfo.ItemName,
            StartingBid = creationInfo.StartingBid,
            StartTime = DateTime.SpecifyKind(creationInfo.StartTime, DateTimeKind.Utc),
            PostedDate = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc),
            Category = creationInfo.Category,
            EndTime = this.CreateEndTime(creationInfo.StartTime, creationInfo.Duration),
            Duration = creationInfo.Duration
        };

        _context.Add(newCatlogItem);
        await _context.SaveChangesAsync();


        await _catalogEventPublisher.PublishToLiveAuctionsAsync(new NewItemEvent
        {
            BidId = newCatlogItem.Id,
            HostId = userId,
            StartTime = newCatlogItem.StartTime,
            EndTime = newCatlogItem.EndTime,
            StartingBid = newCatlogItem.StartingBid
        });
        
        return Result<Guid>.Ok(newCatlogItem.Id);

    }

    public async Task<Result<bool>> DeleteCatalogItem(Guid itemId, Guid userId)
    {
        var item = await _context.CatalogItems.FirstOrDefaultAsync(c => c.Id == itemId);
        if (item == null) return Result<bool>.Fail("Item does not exist");
        
        if (item.HostId != userId) return Result<bool>.Fail("You are not the owner of this bid");

        _context.CatalogItems.Remove(item);
        await _context.SaveChangesAsync();
        
        return Result<bool>.Ok(true);
    }

    private DateTime CreateEndTime(DateTime startTime, int duration)
    {
        if (duration < 1) duration = 1;
        else if (duration > 120) duration = 120;

        return DateTime.SpecifyKind(startTime.AddMinutes(duration), DateTimeKind.Utc);
    }
}