namespace HR.Infrastructure.Messaging;

public sealed record ProbeMessage(Guid Id, string Content, DateTimeOffset SentAt);
