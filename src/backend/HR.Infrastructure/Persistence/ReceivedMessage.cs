namespace HR.Infrastructure.Persistence;

// Altyapı doğrulama kaydı; iş modüllerinden bağımsızdır.
public sealed class ReceivedMessage
{
    public Guid Id { get; set; }
    public required string Content { get; set; }
    public DateTimeOffset SentAt { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
