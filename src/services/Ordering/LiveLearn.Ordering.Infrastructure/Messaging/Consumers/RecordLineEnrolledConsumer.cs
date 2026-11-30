using LiveLearn.Ordering.Application.Commands;
using LiveLearn.Ordering.Application.Messages;
using LiveLearn.Ordering.Infrastructure.Contexts;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Ordering.Infrastructure.Messaging.Consumers;


// Purchase saga step (O8): marks the line Enrolled and replies whether the order is now Settled.
internal sealed class RecordLineEnrolledConsumer(ISender mediator, ILogger<RecordLineEnrolledConsumer> logger) : IConsumer<RecordLineEnrolled>
{
    public async Task Consume(ConsumeContext<RecordLineEnrolled> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "Processing message {messageName}, data: {@message}",
            nameof(RecordLineEnrolled), msg);

        var result = await mediator.Send(new RecordLineEnrolledCommand(msg.OrderId, msg.OrderLineId), context.CancellationToken);

        if (!result.IsSuccess)
        {
            // A business error (e.g. an unknown order) is acknowledged without a reply, so the saga waits;
            // logged as an error because the purchase is stuck until someone looks at it.
            logger.LogError(
                "Failed to process message {messageName}, the purchase saga is stuck. Errors: {@errors}",
                nameof(RecordLineEnrolled), result.Errors);
            return;
        }

        await context.Publish(
            new LineOutcomeRecorded(msg.OrderId, msg.OrderLineId, result.Value.StudentId, result.Value.IsSettled),
            context.CancellationToken);

        logger.LogInformation(
            "Successfully processed message {messageName}",
            nameof(RecordLineEnrolled));
    }
}

internal sealed class RecordLineEnrolledConsumerDefinition : ConsumerDefinition<RecordLineEnrolledConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<RecordLineEnrolledConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // An Order.Version conflict with a concurrent change to the same order is retried against fresh state.
        endpointConfigurator.UseMessageRetry(cfg =>
        {
            cfg.Exponential(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(2));
        });
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
