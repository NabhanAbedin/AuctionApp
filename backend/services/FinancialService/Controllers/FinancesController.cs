using FinancialService.Common;
using FinancialService.Models.DTOs;
using FinancialService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FinancesController : ControllerBase
{
    private readonly IFinancesService _service;

    public FinancesController(IFinancesService service)
    {
        _service = service;
    }

    [HttpPatch]
    [Authorize]
    public async Task<IActionResult> UpdateBalance([FromBody] UpdateFinancesDto request)
    {
        var userIdClaim = User.FindFirst("userId")?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();
        
        if (request.IsIncrementing)
        {
             var result = await _service.AddToBalance(request, userId);
             if (!result.Success) return BadRequest(result.Error);

             return NoContent();
        }
        else
        {
            var result = await _service.SubtractFromBalance(request, userId); 
            if (!result.Success) return BadRequest(result.Error);

            return NoContent();
        }
        
        
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<GetFinancesDto>> GetFinances()
    {
        var userIdClaim = User.FindFirst("userId")?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

        var result = await _service.GetBalance(userId);
        if (!result.Success) return NotFound(result.Error);

        return Ok(result.Data);
    }

    [HttpGet("live-auctions")]
    public async Task<ActionResult<int>> GetBalance()
    {
        var userIdClaim = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

        var result = await _service.GetCurrencyAmount(userId);
        if (!result.Success) return NotFound(result.Error);

        return Ok(result.Data);

    }
    
}