using System.Collections.Concurrent;
using MqttWidgetProvider.Models;

namespace MqttWidgetProvider.Services;

public sealed class WidgetStateStore
{
    private readonly ConcurrentDictionary<string, ChannelValue> _values = new();

    public event Action<string>? ChannelUpdated;

    public void Set(ChannelValue value)
    {
        _values[value.ChannelId] = value;
        ChannelUpdated?.Invoke(value.ChannelId);
    }

    public ChannelValue? Get(string channelId)
        => _values.TryGetValue(channelId, out var value) ? value : null;
}
