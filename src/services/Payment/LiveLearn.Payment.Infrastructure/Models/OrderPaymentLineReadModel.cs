namespace LiveLearn.Payment.Infrastructure.Models;


internal sealed class OrderPaymentLineReadModel
{
    public Guid Id { get; set; }
    public Guid OrderPaymentId { get; set; }
    public Guid OrderLineId { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsEnrolled { get; set; }
}
