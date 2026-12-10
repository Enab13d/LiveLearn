namespace LiveLearn.Payment.Domain.Enums;

// D13. Transferred and Failed are final.
public enum PayoutRunItemStatus
{
    Pending,
    Transferred,
    // Stripe refused the transfer; the earnings roll over to the next run.
    Failed
}
