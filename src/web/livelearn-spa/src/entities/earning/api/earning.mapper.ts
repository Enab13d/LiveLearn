import { EarningTotals } from '../model/earning';
import { StatementDto } from './earning.dto';

// Payment supports USD only; no USD row means nothing has been sold yet.
export function toEarningTotals({ totals }: StatementDto): EarningTotals {
  const usd = totals.find((t) => t.currency === 'USD');
  return {
    pending: usd?.pending ?? 0,
    available: usd?.available ?? 0,
    transferred: usd?.transferred ?? 0,
  };
}
