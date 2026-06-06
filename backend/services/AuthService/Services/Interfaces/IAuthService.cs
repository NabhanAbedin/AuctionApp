using AuthService.Models.DTOs;
using AuthService.Common;

namespace AuthService.Services.Interfaces;

public interface IAuthService
{
    public Task<Result<LoginResultDto>> login(loginUserDto loginDetails);
    public Task<Result<LoginResultDto>> register(RegisterUserDto registerDetails);
}