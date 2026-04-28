namespace DeadLetterInspector.DlqInspector.Models;

public class EntitySummary
{
    public required string EntityName { get; init; }
    public required EntityType EntityType { get; init; }
    public string? TopicName { get; init; }
    public long DeadLetterCount { get; set; }
    public ClassifiedReason? TopReason { get; set; }
    public string? TopMessageType { get; set; }
    public DateTimeOffset? OldestMessageEnqueuedAt { get; set; }
    public bool HasError { get; set; }
    public string? ErrorMessage { get; set; }
}

public enum EntityType
{
    Queue,
    Subscription
}
