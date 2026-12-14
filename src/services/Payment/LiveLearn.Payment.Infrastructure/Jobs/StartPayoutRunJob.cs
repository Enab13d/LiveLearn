using LiveLearn.Payment.Application.Commands;
using LiveLearn.Payment.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;
using Quartz;

namespace LiveLearn.Payment.Infrastructure.Jobs;


// Payout run for the month just ended (D11, D14, C2). Thin: one command, no logic.
// Fires daily: the handler is a no-op once the period's run exists, so a failure on the 1st
// (an exception propagates and Quartz logs it) is retried the next day.
[DisallowConcurrentExecution]
internal sealed class StartPayoutRunJob(ISender mediator, ILogger<StartPayoutRunJob> logger) : IJob
{
    public static readonly JobKey Key = new("start-payout-run");

    public async Task Execute(IJobExecutionContext context)
    {
        // ScheduledFireTimeUtc is null only when the job is triggered by hand; then the actual fire time is used.
        var previousMonth = (context.ScheduledFireTimeUtc ?? context.FireTimeUtc).AddMonths(-1);
        var period = PayoutPeriod.Create(previousMonth.Year, previousMonth.Month).Value;

        var result = await mediator.Send(new StartPayoutRunCommand(period), context.CancellationToken);

        if (!result.IsSuccess)
        {
            logger.LogWarning(
                "Job {jobName} failed for period {period}. Errors: {@errors}",
                nameof(StartPayoutRunJob), period, result.Errors);
        }
    }
}
