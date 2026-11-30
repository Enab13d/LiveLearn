using LiveLearn.BuildingBlocks;

namespace LiveLearn.Ordering.Application.Commands;


// Sent by the daily cleanup job; removes Settled / Cancelled purchase saga instances once late events can no
// longer reasonably arrive (O8).
public sealed record DeleteFinishedPurchaseSagasCommand : ICommand;
