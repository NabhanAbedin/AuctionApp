import type { Category, ICatalogItem } from '../interfaces/ICatalogItem';

export interface PaginationDto {
  page?: number;
  pageSize?: number;
}

export interface CatalogSearchDto {
  title?: string;
  startTime?: string;
  category?: Category;
  page?: number;
  pageSize?: number;
}

export interface PagedCatalogResult {
  items: ICatalogItem[];
  total: number;
  page: number;
  pageSize: number;
}

export interface CatalogCreateDto {
  itemName: string;
  startingBid: number;
  category: Category;
  startTime: string;
  duration?: number;
}
