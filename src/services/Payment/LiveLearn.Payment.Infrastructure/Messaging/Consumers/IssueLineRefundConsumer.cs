using LiveLearn.Payment.Application.Commands;
using LiveLearn.Payment.Application.Messages;
using LiveLearn.Payment.Infrastructure.Contexts;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Infrastructure.Messaging.Consumers;


internal sealed class IssueLineRefundConsumer(ISender mediator, ILogger<IssueLineRefundConsumer> logger)
    : IConsumer<IssueLineRefund>
{
    public async Task Consume(ConsumeContext<IssueLineRefund> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "Processing message {messageName}, data: {@message}",
            nameof(IssueLineRefund), msg);

        var result = await mediator.Send(new IssueLineRefundCommand(msg.OrderId, msg.OrderLineId), context.CancellationToken);

        if (result.IsSuccess)
        {
            logger.LogInformation(
                "Successfully processed message {messageName}",
                nameof(IssueLineRefund));
            return;
        }

        // Acknowledged, not retried: a business failure won't change on redelivery.
        logger.LogWarning(
            "Failed to process message {messageName}. Errors: {@errors}",
            nameof(IssueLineRefund), result.Errors);
    }
}

internal sealed class IssueLineRefundConsumerDefinition : ConsumerDefinition<IssueLineRefundConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<IssueLineRefundConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // transient Stripe errors (network, 429, 5xx) and Version conflicts are retried; the idempotency key
        // keeps a retried create from issuing a second refund (D14)
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
