using System.Threading;
using MqttWidgetProvider.Models;

namespace MqttWidgetProvider.Services;

public sealed class ConfigSaveScheduler
{
    private readonly ConfigFileService _fileService;
    private CancellationTokenSource? _cts;
    private readonly TimeSpan _delay = TimeSpan.FromMilliseconds(600);

    public ConfigSaveScheduler(ConfigFileService fileService)
    {
        _fileService = fileService;
    }

    public void Schedule(AppConfig config)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _ = SaveDelayedAsync(config, _cts.Token);
    }

    private async Task SaveDelayedAsync(AppConfig config, CancellationToken token)
    {
        try
        {
            await Task.Delay(_delay, token);
            await _fileService.SaveAsync(config, token);
        }
        catch (OperationCanceledException)
        {
            // Ignore expected debounce cancellations.
        }
    }
}
