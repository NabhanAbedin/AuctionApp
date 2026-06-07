using FinancialService.Common;
using FinancialService.Models.DTOs;

namespace FinancialService.Services.Interfaces;

public interface IFinancesService
{
    public Task<Result<bool>> AddToBalance(UpdateFinancesDto request, Guid userId);
    public Task<Result<bool>> SubtractFromBalance(UpdateFinancesDto request, Guid userId);
    public Task<Result<GetFinancesDto>> GetBalance(Guid userId);
    public Task<Result<int>> GetCurrencyAmount(Guid userId);
}