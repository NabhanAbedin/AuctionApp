import type { CatalogSearchDto, PagedCatalogResult } from '../DTOs/CatalogDTOs';
import type { ICatalogItem } from '../interfaces/ICatalogItem';

const BASE_URL = import.meta.env.VITE_CATALOG_URL;

function buildQuery(params: Record<string, string | number | undefined>): string {
  const entries = Object.entries(params).filter(([, v]) => v !== undefined && v !== '');
  if (!entries.length) return '';
  return '?' + entries.map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(String(v))}`).join('&');
}

export async function searchCatalog(dto: CatalogSearchDto): Promise<PagedCatalogResult> {
  const query = buildQuery({
    title: dto.title,
    startTime: dto.startTime,
    category: dto.category,
    page: dto.page,
    pageSize: dto.pageSize,
  });
  const res = await fetch(`${BASE_URL}/search${query}`);
  if (res.status === 404) return { items: [], total: 0, page: dto.page ?? 1, pageSize: dto.pageSize ?? 20 };
  if (!res.ok) throw new Error('Failed to search catalog');
  return res.json();
}

export async function getCatalogItemById(id: string): Promise<ICatalogItem> {
  const res = await fetch(`${BASE_URL}/${id}`);
  if (!res.ok) throw new Error('Catalog item not found');
  return res.json();
}

export async function createCatalogItem(dto: object, token: string): Promise<void> {
  const res = await fetch(BASE_URL, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      Authorization: `Bearer ${token}`,
    },
    body: JSON.stringify(dto),
  });
  if (!res.ok) throw new Error('Failed to create catalog item');
}

export async function deleteCatalogItem(id: string, token: string): Promise<void> {
  const res = await fetch(`${BASE_URL}/${id}`, {
    method: 'DELETE',
    headers: { Authorization: `Bearer ${token}` },
  });
  if (!res.ok) throw new Error('Failed to delete catalog item');
}
