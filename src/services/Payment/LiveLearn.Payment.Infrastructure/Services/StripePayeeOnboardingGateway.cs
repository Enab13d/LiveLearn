using System.Net;
using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Errors;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Stripe.V2.Core;

namespace LiveLearn.Payment.Infrastructure.Services;


// Tutors as Accounts v2 recipients with Stripe-hosted onboarding (D2, D3).
internal sealed class StripePayeeOnboardingGateway(Stripe.StripeClient stripeClient, IOptions<StripeOptions> stripeOptions) : IPayeeOnboardingGateway
{
    // Stripe's code for a key reused with different parameters; any other 409 is a parallel request
    // with the same key still running.
    private const string IdempotencyMismatchCode = "idempotency_error";

    private const string RequirementsPastDueCode = "requirements_past_due";

    private readonly AccountService _accounts = stripeClient.V2.Core.Accounts;
    private readonly AccountLinkService _accountLinks = stripeClient.V2.Core.AccountLinks;

    public async Task<Result<string>> CreateAccountAsync(string email, string displayName, string idempotencyKey, CancellationToken ct)
    {
        // D2. Express Dashboard requires the platform to collect fees and carry losses; the rest of the
        // identity (entity type, bank account) is collected by the hosted onboarding.
        var createOptions = new AccountCreateOptions
        {
            ContactEmail = email,
            DisplayName = displayName,
            Dashboard = "express",
            Identity = new AccountCreateIdentityOptions { Country = "us" },
            Defaults = new AccountCreateDefaultsOptions
            {
                Responsibilities = new AccountCreateDefaultsResponsibilitiesOptions
                {
                    FeesCollector = "application",
                    LossesCollector = "application",
                },
            },
            Configuration = new AccountCreateConfigurationOptions
            {
                Recipient = new AccountCreateConfigurationRecipientOptions
                {
                    Capabilities = new AccountCreateConfigurationRecipientCapabilitiesOptions
                    {
                        StripeBalance = new AccountCreateConfigurationRecipientCapabilitiesStripeBalanceOptions
                        {
                            StripeTransfers = new AccountCreateConfigurationRecipientCapabilitiesStripeBalanceStripeTransfersOptions
                            {
                                Requested = true,
                            },
                        },
                    },
                },
            },
        };

        try
        {
            var account = await _accounts.CreateAsync(createOptions, new Stripe.RequestOptions { IdempotencyKey = idempotencyKey }, ct);
            return account.Id;
        }
        // 400: Stripe refused the request itself; 409 idempotency_error: the key was reused with different
        // parameters (e.g. changed email claim). Resending changes neither. A 409 for a parallel request
        // with the same key, 429 and 5xx propagate so the caller retries (D14).
        catch (Stripe.StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.BadRequest
            || (ex.HttpStatusCode is HttpStatusCode.Conflict && ex.StripeError?.Code == IdempotencyMismatchCode))
        {
            return Result<string>.Failure(PayoutAccountErrors.Rejected(ex.StripeError?.Message ?? ex.Message));
        }
    }

    public async Task<Result<string>> CreateOnboardingLinkAsync(string accountId, CancellationToken ct)
    {
        var options = stripeOptions.Value;

        // D3. No `configurations` here: Stripe.net 53.1.0 has no such option and the API rejects it; the link
        // onboards the configurations the account was created with.
        var linkOptions = new AccountLinkCreateOptions
        {
            Account = accountId,
            UseCase = new AccountLinkCreateUseCaseOptions
            {
                Type = "account_onboarding",
                AccountOnboarding = new AccountLinkCreateUseCaseAccountOnboardingOptions
                {
                    ReturnUrl = options.PayoutOnboardingReturnUrl,
                    RefreshUrl = options.PayoutOnboardingRefreshUrl,
                    // Everything up front, so the tutor isn't sent back for more later.
                    CollectionOptions = new AccountLinkCreateUseCaseAccountOnboardingCollectionOptionsOptions
                    {
                        Fields = "eventually_due",
                    },
                },
            },
        };

        try
        {
            var link = await _accountLinks.CreateAsync(linkOptions, cancellationToken: ct);
            return link.Url;
        }
        catch (Stripe.StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.NotFound)
        {
            return Result<string>.Failure(PayoutAccountErrors.UnknownAccount(accountId));
        }
        catch (Stripe.StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.BadRequest)
        {
            return Result<string>.Failure(PayoutAccountErrors.Rejected(ex.StripeError?.Message ?? ex.Message));
        }
    }

    public async Task<Result<PayeeAccountState>> GetAccountAsync(string accountId, CancellationToken ct)
    {
        Account account;
        try
        {
            // v2 omits configuration blocks unless they are included.
            account = await _accounts.GetAsync(
                accountId, new AccountGetOptions { Include = ["configuration.recipient"] }, cancellationToken: ct);
        }
        catch (Stripe.StripeException ex) when (ex.HttpStatusCode is HttpStatusCode.NotFound)
        {
            return Result<PayeeAccountState>.Failure(PayoutAccountErrors.UnknownAccount(accountId));
        }

        var transfers = account.Configuration?.Recipient?.Capabilities?.StripeBalance?.StripeTransfers;

        // D3: Ready ⇔ transfers active; Restricted ⇔ not active because a requirement is past due;
        // anything else (onboarding not finished, under review, unknown values) is PendingVerification.
        var status = transfers switch
        {
            { Status: "active" } => PayeeAccountStatus.Ready,
            _ when transfers?.StatusDetails?.Any(d => d.Code == RequirementsPastDueCode) == true => PayeeAccountStatus.Restricted,
            _ => PayeeAccountStatus.PendingVerification,
        };

        // The v2 Account exposes no payout bank account to build "Bank •••• 6789" from, and v1 external
        // accounts don't apply to Accounts v2, so there is no label for now.
        return new PayeeAccountState(status, DisplayLabel: null);
    }
}
