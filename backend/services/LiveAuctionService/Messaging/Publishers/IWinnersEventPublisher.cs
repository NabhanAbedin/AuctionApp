using LiveAuctionService.Messaging.Events;

namespace LiveAuctionService.Messaging.Publishers;

public interface IWinnersEventPublisher
{
    public Task PublishToCatalogAsync(WinnersAuctionEvent winnersAuctionEvent);
    public Task PublishToFinanceAsync(WinnersFinancesEvent winnersFinancesEvent);
}