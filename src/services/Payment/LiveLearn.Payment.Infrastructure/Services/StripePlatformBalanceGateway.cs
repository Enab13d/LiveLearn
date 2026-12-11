using System.Net;
using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Errors;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Common;
using Stripe;

namespace LiveLearn.Payment.Infrastructure.Services;


// The platform account's own balance and payouts (D4, D8, D11).
internal sealed class StripePlatformBalanceGateway(StripeClient stripeClient) : IPlatformBalanceGateway
{
    // USD only (D1).
    private const string Currency = "usd";

    private const string PayoutRunIdKey = "PayoutRunId";

    private readonly BalanceService _balance = new(stripeClient);
    private readonly BalanceTransactionService _balanceTransactions = new(stripeClient);
    private readonly PayoutService _payouts = new(stripeClient);

    public async Task<PlatformBalance> GetBalanceAsync(CancellationToken ct)
    {
        var balance = await _balance.GetAsync(cancellationToken: ct);

        return new PlatformBalance(SumUsd(balance.Available), SumUsd(balance.Pending));
    }

    public async Task<IReadOnlyList<PlatformBalanceTransaction>> ListBalanceTransactionsAsync(DateTimeOffset since, CancellationToken ct)
    {
        var listOptions = new BalanceTransactionListOptions
        {
            Created = new DateRangeOptions { GreaterThanOrEqual = since.UtcDateTime },
            Limit = 100,
        };

        var transactions = new List<PlatformBalanceTransaction>();
        await foreach (var transaction in _balanceTransactions.ListAutoPagingAsync(listOptions, cancellationToken: ct))
        {
            transactions.Add(new PlatformBalanceTransaction(
                transaction.Id,
                ToKind(transaction.Type),
                transaction.SourceId,
                // Net is what the balance actually moved, the transaction's own fee included.
                StripeAmounts.FromMinorUnits(Math.Abs(transaction.Net), transaction.Currency),
                IsDebit: transaction.Net < 0,
                new DateTimeOffset(transaction.Created, TimeSpan.Zero)));
        }

        // Stripe lists newest first.
        transactions.Reverse();
        return transactions;
    }

    public async Task<Result<string>> CreatePayoutAsync(Money amount, Guid payoutRunId, string idempotencyKey, CancellationToken ct)
    {
        var createOptions = new PayoutCreateOptions
        {
            Amount = StripeAmounts.ToMinorUnits(amount),
            Currency = amount.Currency.ToLowerInvariant(),
            Metadata = new Dictionary<string, string> { [PayoutRunIdKey] = payoutRunId.ToString() },
        };

        try
        {
            var payout = await _payouts.CreateAsync(createOptions, new RequestOptions { IdempotencyKey = idempotencyKey }, ct);
            return payout.Id;
        }
        // 400: Stripe refused the request itself (e.g. the balance is short or no bank account is on file),
        // including a key reused with a different amount (type idempotency_error); resending changes nothing.
        // Everything else propagates: a network error, 409 (a parallel request with the same key still running)
        // and 429 clear on the consumer's retry (D14); a 500 is saved under the key, so the retries replay it
        // until a manual redelivery from _error finds the payout first (D4).
        catch (StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.BadRequest)
        {
            return Result<string>.Failure(PlatformPayoutErrors.Rejected(ex.StripeError?.Message ?? ex.Message));
        }
    }

    // The payout list has no metadata filter; with the manual payout schedule the platform makes about one
    // payout a month, so scanning the ones created since the run is cheap (D4).
    public async Task<string?> FindPayoutByRunIdAsync(Guid payoutRunId, DateTimeOffset since, CancellationToken ct)
    {
        var listOptions = new PayoutListOptions
        {
            Created = new DateRangeOptions { GreaterThanOrEqual = since.UtcDateTime },
            Limit = 100,
        };

        var runId = payoutRunId.ToString();
        var payout = await _payouts.ListAutoPagingAsync(listOptions, cancellationToken: ct)
            .FirstOrDefaultAsync(e => e.Metadata.TryGetValue(PayoutRunIdKey, out var value) && value == runId, ct);

        return payout?.Id;
    }

    public async Task<Result<PlatformPayoutState>> GetPayoutAsync(string payoutId, CancellationToken ct)
    {
        Payout payout;
        try
        {
            payout = await _payouts.GetAsync(payoutId, cancellationToken: ct);
        }
        catch (StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.NotFound)
        {
            return Result<PlatformPayoutState>.Failure(PlatformPayoutErrors.UnknownPayout(payoutId));
        }

        var status = payout.Status switch
        {
            "paid" => PlatformPayoutStatus.Paid,
            "failed" or "canceled" => PlatformPayoutStatus.Failed,
            // "pending", "in_transit".
            _ => PlatformPayoutStatus.InTransit,
        };

        return new PlatformPayoutState(
            StripeAmounts.FromMinorUnits(payout.Amount, payout.Currency),
            status,
            new DateTimeOffset(payout.ArrivalDate, TimeSpan.Zero));
    }

    // One entry per currency; anything but USD is ignored (D1).
    private static Money SumUsd(IEnumerable<BalanceAmount> amounts) =>
        StripeAmounts.FromMinorUnits(amounts.Where(e => e.Currency == Currency).Sum(e => e.Amount), Currency);

    private static BalanceTransactionKind ToKind(string type) => type switch
    {
        "charge" or "payment" => BalanceTransactionKind.Charge,
        "refund" or "payment_refund" => BalanceTransactionKind.Refund,
        "refund_failure" or "payment_failure_refund" => BalanceTransactionKind.RefundFailure,
        "transfer" => BalanceTransactionKind.Transfer,
        "payout" => BalanceTransactionKind.Payout,
        "payout_failure" or "payout_cancel" => BalanceTransactionKind.PayoutFailure,
        // Stripe fees, adjustments, disputes, transfer reversals and anything new.
        _ => BalanceTransactionKind.Other,
    };
}
