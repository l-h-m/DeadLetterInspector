using Azure.Messaging.ServiceBus;
using DeadLetterInspector.DlqInspector.MassTransit;
using DeadLetterInspector.DlqInspector.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DeadLetterInspector.DlqInspector.Services;

public class DeadLetterService(
    ServiceBusClient client,
    NamespaceScanner scanner,
    IConfiguration configuration,
    ILogger<DeadLetterService> logger) : IDeadLetterService
{
    private int PeekSummaryCount => configuration.GetValue("ServiceBus:PeekSummaryCount", 50);
    private int PeekDetailCount => configuration.GetValue("ServiceBus:PeekDetailCount", 200);

    public async Task<List<EntitySummary>> GetEntitySummariesAsync(CancellationToken ct = default)
    {
        var entities = await scanner.GetEntitiesWithDeadLettersAsync(ct);

        await Parallel.ForEachAsync(entities, ct, async (entity, innerCt) =>
        {
            try
            {
                var messages = await PeekDlqAsync(entity.EntityType, entity.EntityName, entity.TopicName, PeekSummaryCount, innerCt);

                if (messages.Count == 0) return;

                entity.TopReason = messages
                    .GroupBy(m => m.Reason)
                    .OrderByDescending(g => g.Count())
                    .First().Key;

                entity.TopMessageType = messages
                    .Where(m => m.MtMessageType != null)
                    .GroupBy(m => m.MtMessageType)
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault()?.Key;

                entity.OldestMessageEnqueuedAt = messages.Min(m => m.EnqueuedAt);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to peek DLQ for {EntityType} {EntityName}", entity.EntityType, entity.EntityName);
                entity.HasError = true;
                entity.ErrorMessage = ex.Message;
            }
        });

        return entities;
    }

    public async Task<List<DeadLetteredMessage>> GetMessagesAsync(EntityType entityType, string entityName, string? topicName, CancellationToken ct = default)
    {
        return await PeekDlqAsync(entityType, entityName, topicName, PeekDetailCount, ct);
    }

    public async Task<bool> ReplayMessageAsync(EntityType entityType, string entityName, string? topicName, string messageId, CancellationToken ct = default)
    {
        var destination = entityType == EntityType.Queue ? entityName : topicName!;
        var dlqOptions = new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter };

        await using var receiver = CreateReceiver(entityType, entityName, topicName, dlqOptions);
        await using var sender = client.CreateSender(destination);

        try
        {
            ServiceBusReceivedMessage? target = null;
            var abandoned = new List<ServiceBusReceivedMessage>();

            while (target == null)
            {
                var batch = await receiver.ReceiveMessagesAsync(maxMessages: 10, maxWaitTime: TimeSpan.FromSeconds(5), cancellationToken: ct);
                if (batch.Count == 0) break;

                foreach (var msg in batch)
                {
                    if (msg.MessageId == messageId)
                        target = msg;
                    else
                        abandoned.Add(msg);
                }
            }

            foreach (var msg in abandoned)
                await receiver.AbandonMessageAsync(msg, cancellationToken: ct);

            if (target == null) return false;

            var outbound = new ServiceBusMessage(target.Body)
            {
                MessageId = target.MessageId,
                ContentType = target.ContentType,
                Subject = target.Subject,
                CorrelationId = target.CorrelationId
            };

            foreach (var (key, value) in target.ApplicationProperties)
                outbound.ApplicationProperties[key] = value;

            await sender.SendMessageAsync(outbound, ct);
            await receiver.CompleteMessageAsync(target, ct);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to replay message {MessageId} from {EntityType} {EntityName}", messageId, entityType, entityName);
            return false;
        }
    }

    public async Task<int> PurgeAsync(EntityType entityType, string entityName, string? topicName, ClassifiedReason? reason = null, CancellationToken ct = default)
    {
        var dlqOptions = new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter };
        await using var receiver = CreateReceiver(entityType, entityName, topicName, dlqOptions);

        int purged = 0;
        while (true)
        {
            var batch = await receiver.ReceiveMessagesAsync(maxMessages: 50, maxWaitTime: TimeSpan.FromSeconds(5), cancellationToken: ct);
            if (batch.Count == 0) break;

            foreach (var msg in batch)
            {
                if (reason == null || MessageClassifier.Classify(msg) == reason)
                {
                    await receiver.CompleteMessageAsync(msg, ct);
                    purged++;
                }
                else
                {
                    await receiver.AbandonMessageAsync(msg, cancellationToken: ct);
                }
            }
        }

        return purged;
    }

    private async Task<List<DeadLetteredMessage>> PeekDlqAsync(EntityType entityType, string entityName, string? topicName, int maxMessages, CancellationToken ct)
    {
        var options = new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter };
        await using var receiver = CreateReceiver(entityType, entityName, topicName, options);
        var peeked = await receiver.PeekMessagesAsync(maxMessages, cancellationToken: ct);
        return peeked.Select(Map).ToList();
    }

    private ServiceBusReceiver CreateReceiver(EntityType entityType, string entityName, string? topicName, ServiceBusReceiverOptions options)
    {
        return entityType == EntityType.Queue
            ? client.CreateReceiver(entityName, options)
            : client.CreateReceiver(topicName!, entityName, options);
    }

    private static DeadLetteredMessage Map(ServiceBusReceivedMessage msg)
    {
        var body = msg.Body?.ToString();
        return new DeadLetteredMessage
        {
            MessageId = msg.MessageId,
            SequenceNumber = msg.SequenceNumber,
            EnqueuedAt = msg.EnqueuedTime,
            DeliveryCount = msg.DeliveryCount,
            DeadLetterReason = msg.DeadLetterReason,
            DeadLetterErrorDescription = msg.DeadLetterErrorDescription,
            Reason = MessageClassifier.Classify(msg),
            BodyPreview = body?.Length > 100 ? body[..100] : body,
            FullBody = body,
            ApplicationProperties = msg.ApplicationProperties,
            MtMessageType = MassTransitHeaders.GetMessageType(msg),
            MtFaultExceptionType = MassTransitHeaders.GetFaultExceptionType(msg),
            MtFaultMessage = MassTransitHeaders.GetFaultMessage(msg),
            MtFaultStackTrace = MassTransitHeaders.GetFaultStackTrace(msg),
            MtConversationId = MassTransitHeaders.GetConversationId(msg),
            MtCorrelationId = MassTransitHeaders.GetCorrelationId(msg),
            ContentType = msg.ContentType,
            CorrelationId = msg.CorrelationId,
            Label = msg.Subject,
            ExpiresAt = msg.ExpiresAt
        };
    }
}
