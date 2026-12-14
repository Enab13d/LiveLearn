using LiveLearn.Payment.Application.Commands;
using MediatR;
using Microsoft.Extensions.Logging;
using Quartz;

namespace LiveLearn.Payment.Infrastructure.Jobs;


// Daily reconciliation of the ledger against the Stripe balance (D8, D14, C2). Thin: one command, no logic.
// An exception propagates, so Quartz logs it and the next daily run reconciles again.
[DisallowConcurrentExecution]
internal sealed class ReconcileBalanceJob(ISender mediator, ILogger<ReconcileBalanceJob> logger) : IJob
{
    public static readonly JobKey Key = new("reconcile-balance");

    public async Task Execute(IJobExecutionContext context)
    {
        var result = await mediator.Send(new ReconcileBalanceCommand(), context.CancellationToken);

        if (!result.IsSuccess)
        {
            logger.LogWarning(
                "Job {jobName} failed. Errors: {@errors}",
                nameof(ReconcileBalanceJob), result.Errors);
        }
    }
}
