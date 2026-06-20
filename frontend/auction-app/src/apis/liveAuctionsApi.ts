import * as signalR from '@microsoft/signalr';

const HUB_URL = import.meta.env.VITE_AUCTIONS_HUB_URL;

export function createAuctionConnection(token: string): signalR.HubConnection {
  return new signalR.HubConnectionBuilder()
    .withUrl(`${HUB_URL}?access_token=${token}`, {
      skipNegotiation: true,
      transport: signalR.HttpTransportType.WebSockets,
    })
    .withAutomaticReconnect()
    .build();
}
