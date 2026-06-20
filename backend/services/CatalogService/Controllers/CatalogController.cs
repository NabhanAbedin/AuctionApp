using CatalogService.Models.DTOs;
using CatalogService.Models.Entities;
using CatalogService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CatalogController : ControllerBase
{
    private readonly ICatalogService _service;

    public CatalogController(ICatalogService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedCatalogResult>> GetCatalog([FromQuery] PaginationDto paginationDto)
    {
        var result = await _service.GetCatalog(paginationDto);
        return Ok(result.Data);
    }

    [HttpGet("search")]
    public async Task<ActionResult<PagedCatalogResult>> SearchCatalog([FromQuery] CatalogSearchDto searchRequest)
    {
        var result = await _service.SearchCatalog(searchRequest);

        if (!result.Success) return NotFound(result.Error);

        return Ok(result.Data);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CatalogItem>> GetItemById(Guid id)
    {
        var item = await _service.GetItemById(id);
        if (!item.Success) return NotFound(item.Error);

        return Ok(item.Data);
    }


    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateItem([FromBody] CatalogCreateDto createInfo)
    {
        var userIdClaim = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

        var username = User.Identity?.Name;
        if (string.IsNullOrEmpty(username)) return Unauthorized();

        var result = await _service.CreateCatalogItem(createInfo, userId, username);
        if (!result.Success) return BadRequest(result.Error);

        return CreatedAtAction(nameof(GetItemById), new { id = result.Data }, new { id = result.Data });

    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> DeleteItem(Guid id)
    {
        var userIdClaim = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

        var result = await _service.DeleteCatalogItem(id, userId);
        if (!result.Success) return Forbid();

        return NoContent();
    }
}