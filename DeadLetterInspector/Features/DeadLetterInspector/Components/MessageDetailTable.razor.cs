using DeadLetterInspector.DlqInspector.Models;
using DeadLetterInspector.DlqInspector.Services;
using Microsoft.AspNetCore.Components;

namespace DeadLetterInspector.DlqInspector.Components;

public partial class MessageDetailTable
{
    [Inject] private IDeadLetterService DeadLetterService { get; set; } = default!;

    [Parameter] public List<DeadLetteredMessage>? Messages { get; set; }
    [Parameter] public EntityType EntityType { get; set; }
    [Parameter] public string EntityName { get; set; } = string.Empty;
    [Parameter] public string? TopicName { get; set; }
    [Parameter] public EventCallback OnChanged { get; set; }

    private string? _confirmingReplay;
    private string? _confirmingDiscard;
    private DeadLetteredMessage? _selectedMessage;
    private bool _modalVisible;

    private void ViewMessage(DeadLetteredMessage msg)
    {
        _selectedMessage = msg;
        _modalVisible = true;
    }

    private void CloseModal()
    {
        _modalVisible = false;
        _selectedMessage = null;
    }

    private void RequestReplay(string messageId) => _confirmingReplay = messageId;
    private void RequestDiscard(string messageId) => _confirmingDiscard = messageId;
    private void CancelConfirm() { _confirmingReplay = null; _confirmingDiscard = null; }

    private async Task ConfirmReplay(string messageId)
    {
        _confirmingReplay = null;
        await DeadLetterService.ReplayMessageAsync(EntityType, EntityName, TopicName, messageId);
        await OnChanged.InvokeAsync();
    }

    private async Task ConfirmDiscard(string messageId)
    {
        _confirmingDiscard = null;
        await DeadLetterService.PurgeAsync(EntityType, EntityName, TopicName);
        await OnChanged.InvokeAsync();
    }

    internal static string ReasonBadgeClass(ClassifiedReason reason) => reason switch
    {
        ClassifiedReason.SchemaFailure => "bg-danger",
        ClassifiedReason.MaxDeliveryExceeded => "bg-warning text-dark",
        ClassifiedReason.TTLExpired => "bg-warning text-dark",
        ClassifiedReason.ExplicitDeadLetter => "bg-secondary",
        _ => "bg-secondary"
    };

    internal static string TruncateId(string id) =>
        id.Length > 12 ? $"{id[..8]}…" : id;

    internal static string RelativeTime(DateTimeOffset dt)
    {
        var diff = DateTimeOffset.UtcNow - dt;
        return diff.TotalDays >= 1 ? $"{(int)diff.TotalDays}d ago"
            : diff.TotalHours >= 1 ? $"{(int)diff.TotalHours}h ago"
            : $"{(int)diff.TotalMinutes}m ago";
    }
}
