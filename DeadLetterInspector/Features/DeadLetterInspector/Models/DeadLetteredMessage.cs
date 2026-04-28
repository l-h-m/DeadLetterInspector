namespace DeadLetterInspector.DlqInspector.Models;

public class DeadLetteredMessage
{
    public required string MessageId { get; init; }
    public long SequenceNumber { get; init; }
    public DateTimeOffset EnqueuedAt { get; init; }
    public int DeliveryCount { get; init; }
    public string? DeadLetterReason { get; init; }
    public string? DeadLetterErrorDescription { get; init; }
    public ClassifiedReason Reason { get; init; }
    public string? BodyPreview { get; init; }
    public string? FullBody { get; init; }
    public IReadOnlyDictionary<string, object> ApplicationProperties { get; init; } = new Dictionary<string, object>();
    public string? MtMessageType { get; init; }
    public string? MtFaultExceptionType { get; init; }
    public string? MtFaultMessage { get; init; }
    public string? MtFaultStackTrace { get; init; }
    public string? MtConversationId { get; init; }
    public string? MtCorrelationId { get; init; }
    public string? ContentType { get; init; }
    public string? CorrelationId { get; init; }
    public string? Label { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
}
