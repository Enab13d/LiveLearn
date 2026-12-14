using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Commands;
using LiveLearn.Payment.Infrastructure.Configuration;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using Stripe.Events;
using EventNotification = Stripe.V2.Core.EventNotification;

namespace LiveLearn.Payment.API.Controllers;


// Called by Stripe, not by users: the signature replaces the JWT. The matching command runs inline;
// a failure returns 5xx and Stripe redelivers, so every command must be idempotent (D15).
[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class WebhooksController(
    ISender mediator,
    StripeClient stripeClient,
    IOptions<StripeOptions> stripeOptions,
    ILogger<WebhooksController> logger) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("stripe")]
    public async Task<IActionResult> Stripe(CancellationToken ct)
    {
        if (await ReadSignedRequestAsync(ct) is not var (payload, signature))
            return BadRequest();

        Event stripeEvent;
        try
        {
            // Also rejects events rendered in an API version other than the one Stripe.net pins.
            stripeEvent = EventUtility.ConstructEvent(
                payload, signature, stripeOptions.Value.PlatformWebhookSecret);
        }
        catch (StripeException ex)
        {
            logger.LogWarning(ex, "Rejected a Stripe webhook");
            return BadRequest();
        }

        Result result;
        switch (stripeEvent.Data.Object)
        {
            case Session session when stripeEvent.Type == EventTypes.CheckoutSessionCompleted:
                result = await mediator.Send(new ConfirmPaymentCommand(session.Id), ct);
                break;

            case Session session when stripeEvent.Type == EventTypes.CheckoutSessionExpired:
                result = await mediator.Send(new ExpirePaymentCommand(session.Id), ct);
                break;

            // Acts on the re-read refund's status, not on the event's name (D14).
            case Refund refund when stripeEvent.Type is EventTypes.RefundCreated or EventTypes.RefundUpdated or EventTypes.RefundFailed:
                result = await mediator.Send(new SyncRefundStatusCommand(refund.Id), ct);
                break;

            // The platform's own payout of its commission (D4); acts on the re-read payout's status. Connected
            // accounts' payouts arrive on stripe-connect.
            case Payout payout when stripeEvent.Type is EventTypes.PayoutPaid or EventTypes.PayoutFailed:
                result = await mediator.Send(new RecordPlatformPayoutCommand(payout.Id), ct);
                break;

            // Disputes are out of scope: logged for a person to handle (D7).
            case Dispute dispute:
                logger.LogWarning(
                    "ALERT: Stripe dispute event {EventType} {EventId} for dispute {DisputeId}",
                    stripeEvent.Type, stripeEvent.Id, dispute.Id);
                return Ok();

            default:
                logger.LogInformation("Ignored Stripe event {EventType} {EventId}", stripeEvent.Type, stripeEvent.Id);
                return Ok();
        }

        return ToResponse(result, stripeEvent.Type, stripeEvent.Id);
    }

    // Thin v2 events carry only the account ID; the sync re-reads the account, whatever the event says (D15).
    [AllowAnonymous]
    [HttpPost("stripe-thin")]
    public async Task<IActionResult> StripeThin(CancellationToken ct)
    {
        if (await ReadSignedRequestAsync(ct) is not var (payload, signature))
            return BadRequest();

        EventNotification notification;
        try
        {
            notification = stripeClient.ParseEventNotification(payload, signature, stripeOptions.Value.ThinWebhookSecret);
        }
        catch (StripeException ex)
        {
            logger.LogWarning(ex, "Rejected a Stripe thin webhook");
            return BadRequest();
        }

        var accountId = notification switch
        {
            V2CoreAccountIncludingRequirementsUpdatedEventNotification e => e.RelatedObject.Id,
            V2CoreAccountIncludingConfigurationRecipientCapabilityStatusUpdatedEventNotification e => e.RelatedObject.Id,
            _ => null,
        };

        if (accountId is null)
        {
            logger.LogInformation("Ignored Stripe thin event {EventType} {EventId}", notification.Type, notification.Id);
            return Ok();
        }

        var result = await mediator.Send(new SyncPayoutAccountStatusCommand(accountId), ct);

        return ToResponse(result, notification.Type, notification.Id);
    }

    // Connected accounts' payouts end at their bank, after the ledger's transfer: only logged, for a
    // later notification (D14, D15).
    [AllowAnonymous]
    [HttpPost("stripe-connect")]
    public async Task<IActionResult> StripeConnect(CancellationToken ct)
    {
        if (await ReadSignedRequestAsync(ct) is not var (payload, signature))
            return BadRequest();

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                payload, signature, stripeOptions.Value.ConnectWebhookSecret);
        }
        catch (StripeException ex)
        {
            logger.LogWarning(ex, "Rejected a Stripe Connect webhook");
            return BadRequest();
        }

        switch (stripeEvent.Data.Object)
        {
            case Payout payout when stripeEvent.Type == EventTypes.PayoutPaid:
                logger.LogInformation(
                    "Payout {PayoutId} of connected account {StripeAccountId} paid, event {EventId}",
                    payout.Id, stripeEvent.Account, stripeEvent.Id);
                break;

            case Payout payout when stripeEvent.Type == EventTypes.PayoutFailed:
                logger.LogWarning(
                    "Payout {PayoutId} of connected account {StripeAccountId} failed, event {EventId}: {FailureCode} {FailureMessage}",
                    payout.Id, stripeEvent.Account, stripeEvent.Id, payout.FailureCode, payout.FailureMessage);
                break;

            default:
                logger.LogInformation("Ignored Stripe Connect event {EventType} {EventId}", stripeEvent.Type, stripeEvent.Id);
                break;
        }

        return Ok();
    }

    // Null when the request can't be verified: Stripe.net throws a NullReferenceException, not a
    // StripeException, on a missing header.
    private async Task<(string Payload, string Signature)?> ReadSignedRequestAsync(CancellationToken ct)
    {
        var signature = Request.Headers["Stripe-Signature"].ToString();
        if (string.IsNullOrEmpty(signature))
        {
            logger.LogWarning("Rejected a Stripe webhook without a Stripe-Signature header");
            return null;
        }

        // The signature covers the exact bytes, so the body is read raw.
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);

        return (payload, signature);
    }

    // 5xx, not the error's own status: any failure here is worth a redelivery (D15).
    private IActionResult ToResponse(Result result, string eventType, string eventId)
    {
        if (!result.IsSuccess)
        {
            logger.LogError("Stripe event {EventType} {EventId} failed: {@Errors}", eventType, eventId, result.Errors);
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        return Ok();
    }
}
