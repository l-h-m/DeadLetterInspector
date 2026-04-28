using DeadLetterInspector.DlqInspector.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DeadLetterInspector.DlqInspector.Components;

public partial class MessageDetailModal
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public DeadLetteredMessage? Message { get; set; }
    [Parameter] public bool IsVisible { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }

    private bool _copied;

    private async Task Close() => await OnClose.InvokeAsync();

    private async Task CopyBody()
    {
        if (Message?.FullBody == null) return;
        await JS.InvokeVoidAsync("navigator.clipboard.writeText", Message.FullBody);
        _copied = true;
        StateHasChanged();
        await Task.Delay(2000);
        _copied = false;
        StateHasChanged();
    }
}
