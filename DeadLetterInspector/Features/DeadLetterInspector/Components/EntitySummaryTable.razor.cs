using DeadLetterInspector.DlqInspector.Models;
using Microsoft.AspNetCore.Components;

namespace DeadLetterInspector.DlqInspector.Components;

public partial class EntitySummaryTable
{
    [Parameter] public List<EntitySummary>? Summaries { get; set; }
    [Parameter] public int TotalScanned { get; set; }
    [Parameter] public EventCallback<EntitySummary> OnEntitySelected { get; set; }

    internal static string ReasonBadgeClass(ClassifiedReason reason) => reason switch
    {
        ClassifiedReason.SchemaFailure => "bg-danger",
        ClassifiedReason.MaxDeliveryExceeded => "bg-warning text-dark",
        ClassifiedReason.TTLExpired => "bg-warning text-dark",
        ClassifiedReason.ExplicitDeadLetter => "bg-secondary",
        _ => "bg-secondary"
    };

    internal static string RelativeTime(DateTimeOffset dt)
    {
        var diff = DateTimeOffset.UtcNow - dt;
        return diff.TotalDays >= 1 ? $"{(int)diff.TotalDays}d ago"
            : diff.TotalHours >= 1 ? $"{(int)diff.TotalHours}h ago"
            : $"{(int)diff.TotalMinutes}m ago";
    }
}
