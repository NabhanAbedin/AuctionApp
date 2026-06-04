using FinancialService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialService.Data;

public class FinancialServiceContext : DbContext
{
    public FinancialServiceContext(DbContextOptions<FinancialServiceContext> options): base(options) {}
    
    public DbSet<UserBalance> UserBalances { get; set; }
}