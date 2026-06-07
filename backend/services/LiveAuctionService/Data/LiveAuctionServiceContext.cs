using LiveAuctionService.Models;
using Microsoft.EntityFrameworkCore;

namespace LiveAuctionService.Data;

public class LiveAuctionServiceContext : DbContext
{
    public LiveAuctionServiceContext(DbContextOptions<LiveAuctionServiceContext> options): base(options) {}
    
    public DbSet<LiveAuction> LiveAuctions { get; set; }
    public DbSet<AuctionMessage> AuctionMessages { get; set;  }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LiveAuction>()
            .Property(l => l.Status)
            .HasConversion<string>();
    }
}