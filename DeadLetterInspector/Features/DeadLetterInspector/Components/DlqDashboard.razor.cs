using Azure;
using Azure.Messaging.ServiceBus;
using DeadLetterInspector.DlqInspector.Models;
using DeadLetterInspector.DlqInspector.Services;
using Microsoft.AspNetCore.Components;

namespace DeadLetterInspector.DlqInspector.Components;

public partial class DlqDashboard : ComponentBase
{
    [Inject] private IDeadLetterService DeadLetterService { get; set; } = default!;

    private List<EntitySummary>? _summaries;
    private List<DeadLetteredMessage>? _messages;
    private EntitySummary? _drillDownEntity;
    private string? _errorMessage;
    private bool _loading;
    private int _totalScanned;
    private DateTime? _lastRefreshed;
    private WatchToggle? _watchToggle;

    protected override async Task OnInitializedAsync() => await RefreshAsync();

    private async Task RefreshAsync()
    {
        if (_drillDownEntity != null)
            await RefreshDrillDownAsync();
        else
            await RefreshSummaryAsync();
    }

    private async Task RefreshSummaryAsync()
    {
        _loading = true;
        _errorMessage = null;
        _summaries = null;
        await InvokeAsync(StateHasChanged);

        try
        {
            _summaries = await DeadLetterService.GetEntitySummariesAsync();
            _totalScanned = _summaries.Count;
            _lastRefreshed = DateTime.Now;
        }
        catch (RequestFailedException ex) when (ex.Status == 401 || ex.Status == 403)
        {
            _errorMessage = "Authentication failed — ensure managed identity or connection string is configured correctly.";
        }
        catch (ServiceBusException ex)
        {
            _errorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _loading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task DrillDown(EntitySummary entity)
    {
        _drillDownEntity = entity;
        await RefreshDrillDownAsync();
    }

    private async Task RefreshDrillDownAsync()
    {
        if (_drillDownEntity == null) return;

        _loading = true;
        _messages = null;
        await InvokeAsync(StateHasChanged);

        try
        {
            _messages = await DeadLetterService.GetMessagesAsync(
                _drillDownEntity.EntityType,
                _drillDownEntity.EntityName,
                _drillDownEntity.TopicName);
            _lastRefreshed = DateTime.Now;
        }
        catch (RequestFailedException ex) when (ex.Status == 401 || ex.Status == 403)
        {
            _errorMessage = "Authentication failed — ensure managed identity or connection string is configured correctly.";
        }
        catch (ServiceBusException ex)
        {
            _errorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _loading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task BackToSummary()
    {
        _drillDownEntity = null;
        _messages = null;
        await RefreshSummaryAsync();
    }
}
