using Microsoft.AspNetCore.Components;

namespace DeadLetterInspector.DlqInspector.Components;

public partial class WatchToggle : IDisposable
{
    [Parameter] public EventCallback OnTick { get; set; }

    private Timer? _timer;
    private bool _isWatching;

    public bool IsWatching => _isWatching;

    private void Start()
    {
        _isWatching = true;
        _timer = new Timer(async _ =>
        {
            await OnTick.InvokeAsync();
        }, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
    }

    private void Stop()
    {
        _isWatching = false;
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
