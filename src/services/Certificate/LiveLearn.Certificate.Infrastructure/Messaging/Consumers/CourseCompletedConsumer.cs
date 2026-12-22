using LiveLearn.Certificate.Application.Commands;
using LiveLearn.Certificate.Domain.Errors;
using LiveLearn.Contracts.Enrollment;
using MassTransit;
using LiveLearn.Certificate.Infrastructure.Contexts;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Certificate.Infrastructure.Messaging.Consumers;


// Issues the student's certificate for the completed course.
internal sealed class CourseCompletedConsumer(ISender mediator, ILogger<CourseCompletedConsumer> logger)
    : IConsumer<CourseCompletedEvent>
{
    public async Task Consume(ConsumeContext<CourseCompletedEvent> context)
    {
        var msg = context.Message;

        var result = await mediator.Send(new IssueCertificateCommand(msg.StudentId, msg.CourseId), context.CancellationToken);
        if (result.IsSuccess) return;

        // Not a business error: the user / course projection lags behind; retried until it arrives.
        if (result.FirstError.Code == CertificateErrors.DetailsUnavailable.Code)
            throw new InvalidOperationException(
                $"Student {msg.StudentId} name or course {msg.CourseId} title not projected yet");

        // A business error is acknowledged, not retried.
        logger.LogWarning(
            "Failed to process message {messageName}. Errors: {@errors}",
            nameof(CourseCompletedEvent), result.Errors);
    }
}

internal sealed class CourseCompletedConsumerDefinition : ConsumerDefinition<CourseCompletedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<CourseCompletedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // Covers a lagging projection, a transient S3 error and a concurrent duplicate on the unique index
        // (its retry finds the issued certificate). A projection still missing after ~4 min lands the message in
        // certificate-course-completed_error; move it back once Identity / Catalog has caught up.
        endpointConfigurator.UseMessageRetry(cfg =>
        {
            cfg.Exponential(10, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));
        });
        endpointConfigurator.UseEntityFrameworkOutbox<WriteDbContext>(context);
    }
}
