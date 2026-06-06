using CatalogService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Data;

public class CatalogServiceContext : DbContext
{
    public CatalogServiceContext(DbContextOptions<CatalogServiceContext> options): base(options) {}
    
    public DbSet<CatalogItem> CatalogItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CatalogItem>()
            .Property(c => c.Category)
            .HasConversion<string>();
    }
}