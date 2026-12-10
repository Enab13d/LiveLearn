namespace LiveLearn.Payment.Infrastructure.Models;


internal sealed class PayoutAccountReadModel
{
    public Guid Id { get; set; }
    public Guid TutorId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? DisplayLabel { get; set; }
}
