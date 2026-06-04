using AuthService.Models.DTOs;

namespace AuthService.Services.Interfaces;

public interface IAuthService
{
    public Task<LoginResultDto?> login(loginUserDto loginDetails);
    public Task<LoginResultDto?> register(RegisterUserDto registerDetails);
}