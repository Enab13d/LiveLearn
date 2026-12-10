namespace LiveLearn.Payment.Domain.Enums;

// D13. Completed and Aborted are final.
public enum PayoutRunStatus
{
    // Transfers are under way.
    Started,
    // No item is Pending any more.
    Completed,
    // The platform's available balance didn't cover the run; nothing was transferred (D11).
    Aborted
}
