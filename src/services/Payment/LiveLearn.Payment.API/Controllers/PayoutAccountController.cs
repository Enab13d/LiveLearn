using LiveLearn.Payment.API.Extensions;
using LiveLearn.Payment.Application.Commands;
using LiveLearn.Payment.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Payment.API.Controllers;


// The caller's own payout account as a tutor; the tutor is always the token's sub (D3).
[Authorize]
[ApiController]
[Route("api/payout-account")]
public sealed class PayoutAccountController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyPayoutAccountQuery(), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    // Also called by the SPA's refresh page: an expired link is replaced by a fresh one (D3).
    [HttpPost("onboarding")]
    public async Task<IActionResult> StartOnboarding(CancellationToken ct)
    {
        var result = await mediator.Send(new StartPayoutOnboardingCommand(), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    // Called by the SPA's return page, so the status is current without waiting for the webhook (D3).
    [HttpPost("sync")]
    public async Task<IActionResult> Sync(CancellationToken ct)
    {
        var result = await mediator.Send(new SyncMyPayoutAccountStatusCommand(), ct);

        return result.IsSuccess ? NoContent() : this.ToProblemResult(result.Errors);
    }
}
