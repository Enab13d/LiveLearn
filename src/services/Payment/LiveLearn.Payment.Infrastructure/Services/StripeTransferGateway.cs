using System.Net;
using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Errors;
using LiveLearn.Payment.Application.Services;
using Stripe;

namespace LiveLearn.Payment.Infrastructure.Services;


// Transfers from the platform balance to connected accounts (D11).
internal sealed class StripeTransferGateway(StripeClient stripeClient) : ITransferGateway
{
    private const string PayoutRunIdKey = "PayoutRunId";
    private const string PayoutRunItemIdKey = "PayoutRunItemId";

    private readonly TransferService _transfers = new(stripeClient);

    public async Task<Result<string>> CreateTransferAsync(TransferRequest request, string idempotencyKey, CancellationToken ct)
    {
        var createOptions = new TransferCreateOptions
        {
            Destination = request.DestinationAccountId,
            Amount = StripeAmounts.ToMinorUnits(request.Amount),
            Currency = request.Amount.Currency.ToLowerInvariant(),
            // The transfer list can be filtered by group but not by metadata, so the item ID doubles as the
            // group: FindTransferByItemIdAsync looks it up there (D11).
            TransferGroup = request.PayoutRunItemId.ToString(),
            Metadata = new Dictionary<string, string>
            {
                [PayoutRunIdKey] = request.PayoutRunId.ToString(),
                [PayoutRunItemIdKey] = request.PayoutRunItemId.ToString(),
            },
        };

        try
        {
            var transfer = await _transfers.CreateAsync(createOptions, new RequestOptions { IdempotencyKey = idempotencyKey }, ct);
            return transfer.Id;
        }
        // 400: Stripe refused the request itself (e.g. the destination can't receive transfers, or the balance
        // is short), including a key reused with different parameters (type idempotency_error); resending
        // changes nothing. Everything else propagates: a network error, 409 (a parallel request with the same
        // key still running) and 429 clear on the consumer's retry (D14); a 500 is saved under the key, so the
        // retries replay it and the outcome stays unknown until the key expires and a manual redelivery from
        // _error searches first (D11).
        catch (StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.BadRequest)
        {
            return Result<string>.Failure(TransferErrors.Rejected(ex.StripeError?.Message ?? ex.Message));
        }
    }

    public async Task<string?> FindTransferByItemIdAsync(Guid payoutRunItemId, CancellationToken ct)
    {
        var transfers = await _transfers.ListAsync(
            new TransferListOptions { TransferGroup = payoutRunItemId.ToString(), Limit = 1 },
            cancellationToken: ct);

        return transfers.Data.FirstOrDefault()?.Id;
    }
}
