export interface IJoinedRoomPayload {
  auctionId: string;
  serverTime: string;
  currentBid: number;
}

export interface IBidPlacedPayload {
  userId: string;
  username: string;
  amount: number;
  timestamp: string;
}

export interface IMessageReceivedPayload {
  userId: string;
  username: string;
  content: string;
  timestamp: string;
}
