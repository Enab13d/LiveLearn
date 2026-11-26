namespace LiveLearn.Payment.Domain.Common;


// A ledger account (D8). The platform accounts are fixed; tutor and student accounts exist per party,
// with the party's ID in the code. Balances are never stored: they are sums of journal lines per code.
public sealed record LedgerAccount
{
    public string Code { get; }

    // Set for the tutor accounts, so their journal lines can be queried by tutor (statements).
    public Guid? TutorId { get; }

    private LedgerAccount(string code, Guid? tutorId = null)
    {
        Code = code;
        TutorId = tutorId;
    }

    // Asset: money held by Stripe on the platform balance.
    public static readonly LedgerAccount PspClearing = new("PspClearing");

    // Asset: money paid out to LiveLearn's bank.
    public static readonly LedgerAccount PlatformBank = new("PlatformBank");

    // Income: the platform share of each sale.
    public static readonly LedgerAccount PlatformRevenue = new("PlatformRevenue");

    // Expense: Stripe fees, paid in full by the platform (D5).
    public static readonly LedgerAccount PspFees = new("PspFees");

    // Liability: the tutor share while the refund window is open.
    public static LedgerAccount TutorPayablePending(Guid tutorId) => new($"TutorPayable:Pending:{tutorId}", tutorId);

    // Liability: the tutor share after the refund window closed, until it is transferred.
    public static LedgerAccount TutorPayableAvailable(Guid tutorId) => new($"TutorPayable:Available:{tutorId}", tutorId);

    // Liability: a refund Stripe failed to return, owed to the student (D6).
    public static LedgerAccount RefundPayable(Guid studentId) => new($"RefundPayable:{studentId}");
}
