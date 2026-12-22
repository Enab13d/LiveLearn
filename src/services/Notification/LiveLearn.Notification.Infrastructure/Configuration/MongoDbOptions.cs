namespace LiveLearn.Notification.Infrastructure.Configuration;

internal sealed class MongoDbOptions
{
    public static string SectionName => "MongoDb";

    // Must point at a replica set (the outbox uses transactions).
    public string ConnectionString { get; set; } = string.Empty;

    public string DatabaseName { get; set; } = "livelearn_notification";
}
