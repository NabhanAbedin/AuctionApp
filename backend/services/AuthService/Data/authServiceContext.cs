using AuthService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Data;

public class authServiceContext : DbContext
{
    public authServiceContext(DbContextOptions<authServiceContext> options) : base(options) {}
    
    public DbSet<User> Users { get; set; } 
}