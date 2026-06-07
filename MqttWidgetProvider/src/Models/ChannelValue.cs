namespace MqttWidgetProvider.Models;

public sealed class ChannelValue
{
    public string ChannelId { get; init; } = string.Empty;
    public string RawPayload { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    public bool? BooleanValue { get; init; }
    public double? NumericValue { get; init; }
}
