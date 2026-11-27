using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent by the daily release job; makes earnings whose refund window has closed payable (D4, D14).
public sealed record ReleaseMaturedEarningsCommand : ICommand;
