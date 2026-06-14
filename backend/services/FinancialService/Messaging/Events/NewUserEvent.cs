namespace FinancialService.Messaging.Events;

public class NewUserEvent
{
    public Guid UserId { get; set; }
    public string Username { get; set; }
    public DateTime CreatedAt { get; set; }
}