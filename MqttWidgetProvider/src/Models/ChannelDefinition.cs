namespace MqttWidgetProvider.Models;

public sealed class ChannelDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string DisplayType { get; set; } = "number"; // boolean | gauge | number
    public double? Min { get; set; }
    public double? Max { get; set; }
    public string? Unit { get; set; }
    public string WidgetSize { get; set; } = "medium";
    public string? TrueText { get; set; } = "ON";
    public string? FalseText { get; set; } = "OFF";
    public double? WarningLow { get; set; }
    public double? WarningHigh { get; set; }
}
