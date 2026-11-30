using LiveLearn.Ordering.Application.Commands;
using LiveLearn.Ordering.Application.Messages;
using LiveLearn.Ordering.Infrastructure.Contexts;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Ordering.Infrastructure.Messaging.Consumers;


// Purchase saga step (O8): marks the order Paid and replies with the lines the saga enrolls.
internal sealed class MarkOrderPaidConsumer(ISender mediator, ILogger<MarkOrderPaidConsumer> logger) : IConsumer<MarkOrderPaid>
{
    public async Task Consume(ConsumeContext<MarkOrderPaid> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "Processing message {messageName}, data: {@message}",
            nameof(MarkOrderPaid), msg);

        var result = await mediator.Send(new MarkOrderPaidCommand(msg.OrderId), context.CancellationToken);

        if (!result.IsSuccess)
        {
            // A business error (e.g. an unknown order) is acknowledged without a reply, so the saga waits;
            // logged as an error because the purchase is stuck until someone looks at it.
            logger.LogError(
                "Failed to process message {messageName}, the purchase saga is stuck. Errors: {@errors}",
                nameof(MarkOrderPaid), result.Errors);
            return;
        }

        var lines = result.Value
            .Select(l => new OrderMarkedPaidLine(l.OrderLineId, l.StudentId, l.CourseId))
            .ToList();

        await context.Publish(new OrderMarkedPaid(msg.OrderId, lines), context.CancellationToken);

        logger.LogInformation(
            "Successfully processed message {messageName}",
            nameof(MarkOrderPaid));
    }
}

internal sealed class MarkOrderPaidConsumerDefinition : ConsumerDefinition<MarkOrderPaidConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<MarkOrderPaidConsumer> consumerConfigurator,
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
