using DeadLetterInspector.DlqInspector.Models;

namespace DeadLetterInspector.DlqInspector.Services;

public interface IDeadLetterService
{
    Task<List<EntitySummary>> GetEntitySummariesAsync(CancellationToken ct = default);
    Task<List<DeadLetteredMessage>> GetMessagesAsync(EntityType entityType, string entityName, string? topicName, CancellationToken ct = default);
    Task<bool> ReplayMessageAsync(EntityType entityType, string entityName, string? topicName, string messageId, CancellationToken ct = default);
    Task<int> PurgeAsync(EntityType entityType, string entityName, string? topicName, ClassifiedReason? reason = null, CancellationToken ct = default);
}
