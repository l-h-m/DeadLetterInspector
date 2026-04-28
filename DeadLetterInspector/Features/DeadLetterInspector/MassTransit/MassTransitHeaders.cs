using Azure.Messaging.ServiceBus;

namespace DeadLetterInspector.DlqInspector.MassTransit;

public static class MassTransitHeaders
{
    private const string MessageTypeKey = "MT-MessageType";
    private const string FaultExceptionTypeKey = "MT-Fault-ExceptionType";
    private const string FaultMessageKey = "MT-Fault-Message";
    private const string FaultStackTraceKey = "MT-Fault-StackTrace";
    private const string ConversationIdKey = "MT-ConversationId";
    private const string CorrelationIdKey = "MT-CorrelationId";

    public static string? GetMessageType(ServiceBusReceivedMessage message) =>
        ParseShortName(GetString(message, MessageTypeKey));

    public static string? GetFaultExceptionType(ServiceBusReceivedMessage message) =>
        ParseShortClassName(GetString(message, FaultExceptionTypeKey));

    public static string? GetFaultMessage(ServiceBusReceivedMessage message) =>
        GetString(message, FaultMessageKey);

    public static string? GetFaultStackTrace(ServiceBusReceivedMessage message) =>
        GetString(message, FaultStackTraceKey);

    public static string? GetConversationId(ServiceBusReceivedMessage message) =>
        GetString(message, ConversationIdKey);

    public static string? GetCorrelationId(ServiceBusReceivedMessage message) =>
        GetString(message, CorrelationIdKey);

    public static bool HasMassTransitHeaders(ServiceBusReceivedMessage message) =>
        message.ApplicationProperties.ContainsKey(MessageTypeKey) ||
        message.ApplicationProperties.ContainsKey(FaultExceptionTypeKey);

    private static string? GetString(ServiceBusReceivedMessage message, string key)
    {
        if (message.ApplicationProperties.TryGetValue(key, out var value) && value is string s)
            return s;
        return null;
    }

    // Parses "urn:message:Namespace:TypeName" → "TypeName"
    private static string? ParseShortName(string? urn)
    {
        if (string.IsNullOrEmpty(urn)) return null;
        var lastColon = urn.LastIndexOf(':');
        return lastColon >= 0 ? urn[(lastColon + 1)..] : urn;
    }

    // Parses "Some.Namespace.ExceptionType" → "ExceptionType"
    private static string? ParseShortClassName(string? fullName)
    {
        if (string.IsNullOrEmpty(fullName)) return null;
        var lastDot = fullName.LastIndexOf('.');
        return lastDot >= 0 ? fullName[(lastDot + 1)..] : fullName;
    }
}
