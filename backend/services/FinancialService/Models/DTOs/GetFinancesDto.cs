namespace FinancialService.Models.DTOs;

public class GetFinancesDto
{
    public string Username { get; set; }
    public int Balance { get; set; }
    public DateTime? UpdatedAt { get; set; } 
}