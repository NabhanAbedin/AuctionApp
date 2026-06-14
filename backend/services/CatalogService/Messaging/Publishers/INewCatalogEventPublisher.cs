using CatalogService.Messaging.Events;

namespace CatalogService.Messaging.Publishers;

public interface INewCatalogEventPublisher
{
    public Task PublishToLiveAuctionsAsync(NewItemEvent newItemEvent);
}