using Azure.Messaging.ServiceBus.Administration;
using DeadLetterInspector.DlqInspector.Models;

namespace DeadLetterInspector.DlqInspector.Services;

public class NamespaceScanner(ServiceBusAdministrationClient adminClient)
{
    public async Task<List<EntitySummary>> GetEntitiesWithDeadLettersAsync(CancellationToken ct = default)
    {
        var results = new List<EntitySummary>();

        await ScanQueuesAsync(results, ct);
        await ScanTopicsAsync(results, ct);

        return results;
    }

    private async Task ScanQueuesAsync(List<EntitySummary> results, CancellationToken ct)
    {
        await foreach (var props in adminClient.GetQueuesRuntimePropertiesAsync(ct))
        {
            if (props.DeadLetterMessageCount > 0)
            {
                results.Add(new EntitySummary
                {
                    EntityName = props.Name,
                    EntityType = EntityType.Queue,
                    DeadLetterCount = props.DeadLetterMessageCount
                });
            }
        }
    }

    private async Task ScanTopicsAsync(List<EntitySummary> results, CancellationToken ct)
    {
        await foreach (var topicProps in adminClient.GetTopicsRuntimePropertiesAsync(ct))
        {
            await foreach (var subProps in adminClient.GetSubscriptionsRuntimePropertiesAsync(topicProps.Name, ct))
            {
                if (subProps.DeadLetterMessageCount > 0)
                {
                    results.Add(new EntitySummary
                    {
                        EntityName = subProps.SubscriptionName,
                        EntityType = EntityType.Subscription,
                        TopicName = topicProps.Name,
                        DeadLetterCount = subProps.DeadLetterMessageCount
                    });
                }
            }
        }
    }
}
