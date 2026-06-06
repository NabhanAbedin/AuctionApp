using AuthService.Models.DTOs;
using AuthService.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using AuthService.Common;

namespace AuthService.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<LoginResultDto>> Register([FromBody] RegisterUserDto registerDetails)
    {
        var result = await _authService.register(registerDetails);
        if (!result.Success) return BadRequest(result.Error);

        return Created("", result.Data);
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResultDto>> Login([FromBody] loginUserDto loginDetails)
    {
        var result = await _authService.login(loginDetails);
        if (!result.Success) return Unauthorized(result.Error);

        return Ok(result.Data);
    }
}