namespace LiveLearn.Payment.Infrastructure.Models;


internal sealed class EarningReadModel
{
    public Guid Id { get; set; }
    public Guid TutorId { get; set; }
    public Guid OrderId { get; set; }
    public Guid OrderLineId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public decimal TutorShareRate { get; set; }
    public DateTimeOffset RefundWindowEndsAt { get; set; }
    public string Status { get; set; } = string.Empty;
}
