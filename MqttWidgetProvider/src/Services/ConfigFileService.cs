using System.Text.Json;
using MqttWidgetProvider.Models;

namespace MqttWidgetProvider.Services;

public sealed class ConfigFileService
{
    private readonly string _configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public async Task SaveAsync(AppConfig config, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(config, _jsonOptions);
        await File.WriteAllTextAsync(_configPath, json, cancellationToken);
    }
}
