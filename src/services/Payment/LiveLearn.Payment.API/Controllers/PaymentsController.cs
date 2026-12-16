using LiveLearn.Payment.API.Dto.QueryParameters;
using LiveLearn.Payment.API.Dto.Requests;
using LiveLearn.Payment.API.Extensions;
using LiveLearn.Payment.Application.Commands;
using LiveLearn.Payment.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Payment.API.Controllers;


[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class PaymentsController(ISender mediator) : ControllerBase
{
    [HttpGet("orders/{orderId:guid}")]
    public async Task<IActionResult> GetOrderPayment(Guid orderId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetOrderPaymentQuery(orderId), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpGet("orders/{orderId:guid}/checkout")]
    public async Task<IActionResult> GetCheckout(Guid orderId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCheckoutQuery(orderId), ct);

        if (!result.IsSuccess) return this.ToProblemResult(result.Errors);

        // No URL yet: the session is still being created, the client polls again (D16).
        return result.Value.Url is null ? Accepted() : Ok(result.Value);
    }

    // 202: the refund runs at Stripe after this request; its outcome reaches Ordering as OrderLineRefunded /
    // OrderLineRefundFailed. 404 for someone else's order, 409 when the line can't be refunded (D6, D14).
    [HttpPost("orders/{orderId:guid}/lines/{lineId:guid}/refund")]
    public async Task<IActionResult> RequestLineRefund(Guid orderId, Guid lineId, [FromBody] RequestLineRefundDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new RequestLineRefundCommand(orderId, lineId, request.Reason, ByStudent: true), ct);

        return result.IsSuccess ? Accepted() : this.ToProblemResult(result.Errors);
    }

    // The caller's statement as a tutor; empty for anyone who has never sold a course (D8).
    [HttpGet("earnings/my")]
    public async Task<IActionResult> GetMyStatement([FromQuery] PageableQueryParams paging, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyStatementQuery(paging.PageNumber, paging.PageSize), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }
}
