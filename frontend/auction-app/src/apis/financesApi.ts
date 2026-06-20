import type { GetFinancesDto, UpdateFinancesDto } from '../DTOs/FinancesDTOs';

const BASE_URL = import.meta.env.VITE_FINANCES_URL;

export async function getFinances(token: string): Promise<GetFinancesDto> {
  const res = await fetch(BASE_URL, {
    headers: { Authorization: `Bearer ${token}` },
  });
  if (!res.ok) throw new Error('Failed to fetch finances');
  return res.json();
}

export async function updateFinances(dto: UpdateFinancesDto, token: string): Promise<void> {
  const res = await fetch(BASE_URL, {
    method: 'PATCH',
    headers: {
      'Content-Type': 'application/json',
      Authorization: `Bearer ${token}`,
    },
    body: JSON.stringify(dto),
  });
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || 'Failed to update finances');
  }
}
