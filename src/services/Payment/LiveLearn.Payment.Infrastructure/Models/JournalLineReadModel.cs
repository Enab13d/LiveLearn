namespace LiveLearn.Payment.Infrastructure.Models;


internal sealed class JournalLineReadModel
{
    public Guid Id { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public Guid? TutorId { get; set; }
    public Guid? OrderLineId { get; set; }
    // Signed: debits positive, credits negative (D8).
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
}
