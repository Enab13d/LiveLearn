using LiveLearn.Payment.Application.Commands;
using MediatR;
using Microsoft.Extensions.Logging;
using Quartz;

namespace LiveLearn.Payment.Infrastructure.Jobs;


// Daily release of earnings whose refund window closed (D4, D14, C2). Thin: one command, no logic.
// An exception propagates, so Quartz logs it and the next daily run picks the earnings up again.
[DisallowConcurrentExecution]
internal sealed class ReleaseMaturedEarningsJob(ISender mediator, ILogger<ReleaseMaturedEarningsJob> logger) : IJob
{
    public static readonly JobKey Key = new("release-matured-earnings");

    public async Task Execute(IJobExecutionContext context)
    {
        var result = await mediator.Send(new ReleaseMaturedEarningsCommand(), context.CancellationToken);

        if (!result.IsSuccess)
        {
            logger.LogWarning(
                "Job {jobName} failed. Errors: {@errors}",
                nameof(ReleaseMaturedEarningsJob), result.Errors);
        }
    }
}
