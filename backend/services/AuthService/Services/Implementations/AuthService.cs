using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthService.Data;
using AuthService.Models.DTOs;
using AuthService.Models.Entities;
using AuthService.Services.Interfaces;
using AuthService.Common;
using AuthService.Messaging.Events;
using AuthService.Messaging.Publishers;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AuthService.Services.Implementations;

public class AuthService : IAuthService
{
    private readonly authServiceContext _context;
    private readonly IConfiguration _configuration;
    private readonly INewUserEventPublisher _newUserEventPublisher;

    public AuthService(authServiceContext context, IConfiguration configuration,
        INewUserEventPublisher newUserEventPublisher)
    {
        _context = context;
        _configuration = configuration;
        _newUserEventPublisher = newUserEventPublisher;
    }

    public async Task<Result<LoginResultDto>> login(loginUserDto loginDetails)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loginDetails.Username);

        if (user == null) return Result<LoginResultDto>.Fail("Invalid username or password");

        if (!BCrypt.Net.BCrypt.Verify(loginDetails.Password, user.Password_hash)) return Result<LoginResultDto>.Fail("Invalid username or password");

        var token = this.GenerateJwtToken(user);

        var result = new LoginResultDto
        {
            Username = user.Username,
            Token = token
        };

        return Result<LoginResultDto>.Ok(result);

    }

    public async Task<Result<LoginResultDto>> register(RegisterUserDto registerDetails)
    {
        if (registerDetails.Password != registerDetails.ConfirmPassword) return Result<LoginResultDto>.Fail("Passwords do not match");
        var userExists = await _context.Users.FirstOrDefaultAsync(u => u.Username == registerDetails.Username);

        if (userExists != null) return Result<LoginResultDto>.Fail("Username exists already");

        if (string.IsNullOrEmpty(registerDetails.Password) || registerDetails.Password.Length <= 6) return Result<LoginResultDto>.Fail("Password does not meet requirements");

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(registerDetails.Password);

        var user = new User
        {
            Username = registerDetails.Username,
            Password_hash = passwordHash,
            Created_at = DateTime.UtcNow
        };

         _context.Users.Add(user);
         await _context.SaveChangesAsync();

         var token = this.GenerateJwtToken(user);

         var result = new LoginResultDto
         {
             Username = user.Username,
             Token = token
         };

         await _newUserEventPublisher.PublishNewUserAsync(new NewUserEvent
         {
             UserId = user.Id,
             Username = user.Username,
             CreatedAt = user.Created_at
         }); 

         return Result<LoginResultDto>.Ok(result);
    }

    private string GenerateJwtToken(User user)
    {
        var key = Encoding.UTF8.GetBytes(_configuration["Jwt:key"]);
        var tokenHandler = new JwtSecurityTokenHandler();

        var claims = new[]
        {
            new Claim("userId", user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(1),
            Issuer = _configuration["Jwt:Issuer"],
            Audience = _configuration["Jwt:audience"],
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature
            )
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}