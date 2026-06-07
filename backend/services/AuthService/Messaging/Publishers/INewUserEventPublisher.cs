using AuthService.Messaging.Events;

namespace AuthService.Messaging.Publishers;

public interface INewUserEventPublisher
{
    public Task PublishNewUserAsync(NewUserEvent userEvent);
}