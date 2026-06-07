using FinancialService.Common;
using FinancialService.Data;
using FinancialService.Models.DTOs;
using FinancialService.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinancialService.Services.Implementations;

public class FinancesService : IFinancesService
{
    private readonly FinancialServiceContext _context;

    public FinancesService(FinancialServiceContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> AddToBalance(UpdateFinancesDto request, Guid userId)
    {
        if (request.Amount >= 10000) return Result<bool>.Fail("Cannot process over 10,000");
        
        var userData = await _context.UserBalances.FirstOrDefaultAsync(u => u.UserId == userId);
        if (userData == null) return Result<bool>.Fail("User does not exist");

        userData.Balance += request.Amount;
        userData.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        
        return Result<bool>.Ok(true);

    }

    public async Task<Result<bool>> SubtractFromBalance(UpdateFinancesDto request, Guid userId)
    {
        var userData = await _context.UserBalances.FirstOrDefaultAsync(u => u.UserId == userId);
        if (userData == null) return Result<bool>.Fail("User does not exist");
        
        if (userData.Balance - request.Amount < 0) return Result<bool>.Fail("Deduction cannot make balance go below 0");

        userData.Balance -= request.Amount;
        userData.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        
        return Result<bool>.Ok(true);
    }

    public async Task<Result<GetFinancesDto>> GetBalance(Guid userId)
    {
        var userData = await _context.UserBalances.FirstOrDefaultAsync(u => u.UserId == userId);
        if (userData == null) return Result<GetFinancesDto>.Fail("User does not exist");

        var userDto = new GetFinancesDto
        {
            Balance = userData.Balance,
            Username = userData.Username,
            UpdatedAt = userData.UpdatedAt
        };
        
        return Result<GetFinancesDto>.Ok(userDto);
        
    }
    public async Task<Result<int>> GetCurrencyAmount(Guid userId)
    {
        var user = await _context.UserBalances
            .FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null) return Result<int>.Fail("User does not exist");
        
        return Result<int>.Ok(user.Balance);
    }
}