using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Dto;

namespace LiveLearn.Payment.Application.Commands;


// The tutor is the caller (sub); email and name come from the token too (D2, D3). Also sent by the SPA's
// refresh page when a link has expired.
public sealed record StartPayoutOnboardingCommand : ICommand<PayoutOnboardingLinkDto>;
