namespace LiveLearn.Payment.Application.Dto;


// Single-use and short-lived: the SPA redirects to it at once and never stores it (D3).
public sealed record PayoutOnboardingLinkDto(string Url);
