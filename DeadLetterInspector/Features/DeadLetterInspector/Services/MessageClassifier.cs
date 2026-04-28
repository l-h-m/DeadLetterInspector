using Azure.Messaging.ServiceBus;
using DeadLetterInspector.DlqInspector.Models;

namespace DeadLetterInspector.DlqInspector.Services;

public static class MessageClassifier
{
    private static readonly string[] SchemaKeywords =
    [
        "deserializ", "JsonException", "InvalidOperationException",
        "SerializationException", "MassTransit.Serialization"
    ];

    private const string MaxDeliveryReason = "MaxDeliveryCountExceeded";
    private const string TtlReason = "TTLExpiredException";

    public static ClassifiedReason Classify(ServiceBusReceivedMessage message)
    {
        var reason = message.DeadLetterReason;

        if (string.IsNullOrEmpty(reason))
            return ClassifiedReason.Unknown;

        if (reason == TtlReason)
            return ClassifiedReason.TTLExpired;

        if (reason == MaxDeliveryReason)
        {
            var description = message.DeadLetterErrorDescription ?? string.Empty;
            return SchemaKeywords.Any(k => description.Contains(k, StringComparison.OrdinalIgnoreCase))
                ? ClassifiedReason.SchemaFailure
                : ClassifiedReason.MaxDeliveryExceeded;
        }

        // Not one of the two ASB system reasons — must be an explicit dead-letter call
        if (reason != MaxDeliveryReason && reason != TtlReason)
            return ClassifiedReason.ExplicitDeadLetter;

        return ClassifiedReason.Unknown;
    }
}
