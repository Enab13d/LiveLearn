// Mapped by Payment from the Stripe account; Ready means transfers are active.
export type PayoutAccountStatus = 'NotStarted' | 'PendingVerification' | 'Ready' | 'Restricted';

/** The signed-in author's payout account, as Payment sends it. */
export interface PayoutAccount {
  status: PayoutAccountStatus;
  // e.g. "Bank •••• 6789"; null until Stripe exposes a bank account to show
  displayLabel: string | null;
}
