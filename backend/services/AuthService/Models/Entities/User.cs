namespace AuthService.Models.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Username { get; set; }
    public string Password_hash { get; set; }
    public DateTime Created_at { get; set; }
}