namespace AuthService.Models.DTOs;

public class RegisterUserDto
{
    public string Username { get; set; }
    public string Password { get; set; }
    public string ConfirmPassword { get; set; }
}