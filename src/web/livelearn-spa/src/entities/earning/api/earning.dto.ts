// Payment's DTOs.

// Pending: inside the refund window. Available: released, not yet transferred. Transferred: paid out.
export interface StatementTotalsDto {
  currency: string;
  pending: number;
  available: number;
  transferred: number;
}

// The statement also carries a page of earnings, which no screen shows yet.
export interface StatementDto {
  // one row per currency, from Payment's ledger; empty until the first sale
  totals: StatementTotalsDto[];
}
