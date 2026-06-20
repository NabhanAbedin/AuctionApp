export interface UpdateFinancesDto {
  amount: number;
  isIncrementing: boolean;
}

export interface GetFinancesDto {
  username: string;
  balance: number;
  updatedAt: string | null;
}
