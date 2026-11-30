using LiveLearn.Ordering.Application.Commands;
using MediatR;
using Microsoft.Extensions.Logging;
using Quartz;

namespace LiveLearn.Ordering.Infrastructure.Jobs;


// Daily cleanup of finished purchase saga instances (O8, C2). Thin: one command, no logic.
// An exception propagates, so Quartz logs it and the next daily run deletes them instead.
[DisallowConcurrentExecution]
internal sealed class DeleteFinishedPurchaseSagasJob(ISender mediator, ILogger<DeleteFinishedPurchaseSagasJob> logger) : IJob
{
    public static readonly JobKey Key = new("delete-finished-purchase-sagas");

    public async Task Execute(IJobExecutionContext context)
    {
        var result = await mediator.Send(new DeleteFinishedPurchaseSagasCommand(), context.CancellationToken);

        if (!result.IsSuccess)
        {
            logger.LogWarning(
                "Job {jobName} failed. Errors: {@errors}",
                nameof(DeleteFinishedPurchaseSagasJob), result.Errors);
        }
    }
}
