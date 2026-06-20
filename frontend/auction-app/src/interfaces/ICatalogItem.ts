export type Category =
  | 'ELECTRONICS'
  | 'FASHION_ACCESSORIES'
  | 'HOME_GARDEN'
  | 'ART_ANTIQUES'
  | 'COLLECTIBLES_MEMORABILIA'
  | 'JEWELRY_WATCHES'
  | 'VEHICLES_AUTO'
  | 'SPORTS_MEMORABILIA'
  | 'TOYS_HOBBIES'
  | 'BOOKS_MEDIA'
  | 'TICKETS_EXPERIENCES'
  | 'INDUSTRIAL_EQUIPMENT';

export interface ICatalogItem {
  id: string;
  hostId: string;
  hostName: string;
  itemName: string;
  startingBid: number;
  winningBid: number | null;
  category: Category;
  postedDate: string;
  startTime: string;
  endTime: string;
  winnerId: string | null;
  duration: number;
}
