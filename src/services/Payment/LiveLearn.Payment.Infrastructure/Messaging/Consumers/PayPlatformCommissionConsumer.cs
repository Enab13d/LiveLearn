using LiveLearn.Payment.Application.Commands;
using LiveLearn.Payment.Application.Messages;
using LiveLearn.Payment.Infrastructure.Contexts;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Infrastructure.Messaging.Consumers;


internal sealed class PayPlatformCommissionConsumer(ISender mediator, ILogger<PayPlatformCommissionConsumer> logger)
    : IConsumer<PayPlatformCommission>
{
    public async Task Consume(ConsumeContext<PayPlatformCommission> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "Processing message {messageName}, data: {@message}",
            nameof(PayPlatformCommission), msg);

        var result = await mediator.Send(new PayPlatformCommissionCommand(msg.PayoutRunId), context.CancellationToken);

        if (result.IsSuccess)
        {
            logger.LogInformation(
                "Successfully processed message {messageName}",
                nameof(PayPlatformCommission));
            return;
        }

        // Acknowledged, not retried: a business failure won't change on redelivery.
        logger.LogWarning(
            "Failed to process message {messageName}. Errors: {@errors}",
            nameof(PayPlatformCommission), result.Errors);
    }
}

internal sealed class PayPlatformCommissionConsumerDefinition : ConsumerDefinition<PayPlatformCommissionConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<PayPlatformCommissionConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // transient Stripe errors (network, 409, 429) are retried; the idempotency key keeps a retried create
        // from making a second payout (D4, D14)
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
