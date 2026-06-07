using System.Text.Json;
using MqttWidgetProvider.Models;

namespace MqttWidgetProvider.Services;

public sealed class AdaptiveCardFactory
{
    public string Build(ChannelDefinition channel, ChannelValue? value)
    {
        return channel.DisplayType.ToLowerInvariant() switch
        {
            "boolean" => BuildBooleanCard(channel, value),
            "gauge"   => BuildGaugeCard(channel, value),
            _         => BuildNumberCard(channel, value)
        };
    }

    private static string BuildBooleanCard(ChannelDefinition channel, ChannelValue? value)
    {
        var isOn = value?.BooleanValue ?? false;
        var text = isOn ? channel.TrueText ?? "ON" : channel.FalseText ?? "OFF";
        var color = isOn ? "good" : "attention";

        var card = new
        {
            type = "AdaptiveCard",
            schema = "http://adaptivecards.io/schemas/adaptive-card.json",
            version = "1.5",
            body = new object[]
            {
                new { type = "TextBlock", text = channel.Title, wrap = true, weight = "Bolder", size = "Medium" },
                new { type = "TextBlock", text, color, weight = "Bolder", size = "ExtraLarge", horizontalAlignment = "Center", spacing = "Medium" },
                new { type = "TextBlock", text = value is null ? "No data yet" : $"Updated {value.Timestamp.LocalDateTime:t}", isSubtle = true, size = "Small", horizontalAlignment = "Center" }
            }
        };

        return JsonSerializer.Serialize(card);
    }

    private static string BuildNumberCard(ChannelDefinition channel, ChannelValue? value)
    {
        var display = value?.NumericValue is double n
            ? $"{n:0.##}{(string.IsNullOrWhiteSpace(channel.Unit) ? string.Empty : " " + channel.Unit)}"
            : "—";

        var card = new
        {
            type = "AdaptiveCard",
            schema = "http://adaptivecards.io/schemas/adaptive-card.json",
            version = "1.5",
            body = new object[]
            {
                new { type = "TextBlock", text = channel.Title, wrap = true, weight = "Bolder", size = "Medium" },
                new { type = "TextBlock", text = display, weight = "Bolder", size = "ExtraLarge", horizontalAlignment = "Center" },
                new { type = "TextBlock", text = value is null ? "No data yet" : $"Topic: {channel.Topic}", isSubtle = true, size = "Small" }
            }
        };

        return JsonSerializer.Serialize(card);
    }

    private static string BuildGaugeCard(ChannelDefinition channel, ChannelValue? value)
    {
        var min = channel.Min ?? 0;
        var max = channel.Max ?? 100;
        var current = value?.NumericValue ?? min;
        var clamped = Math.Max(min, Math.Min(max, current));
        var normalized = max > min ? (clamped - min) / (max - min) : 0;
        var percent = (int)Math.Round(normalized * 100);
        var bar = BuildBar(percent, 16);
        var warning = GetWarningBand(channel, clamped);

        var card = new
        {
            type = "AdaptiveCard",
            schema = "http://adaptivecards.io/schemas/adaptive-card.json",
            version = "1.5",
            body = new object[]
            {
                new { type = "TextBlock", text = channel.Title, wrap = true, weight = "Bolder", size = "Medium" },
                new { type = "TextBlock", text = $"{clamped:0.##}{(string.IsNullOrWhiteSpace(channel.Unit) ? string.Empty : " " + channel.Unit)}", weight = "Bolder", size = "ExtraLarge" },
                new { type = "TextBlock", text = bar, fontType = "Monospace", spacing = "Small" },
                new { type = "TextBlock", text = $"Range {min:0.##}–{max:0.##}  •  {percent}%", isSubtle = true, size = "Small" },
                new { type = "TextBlock", text = warning, color = warning == "Normal" ? "good" : "warning", size = "Small", weight = "Bolder" }
            }
        };

        return JsonSerializer.Serialize(card);
    }

    private static string BuildBar(int percent, int width)
    {
        var filled = (int)Math.Round(width * Math.Clamp(percent, 0, 100) / 100.0);
        return new string('█', filled) + new string('░', Math.Max(0, width - filled));
    }

    private static string GetWarningBand(ChannelDefinition channel, double value)
    {
        if (channel.WarningLow.HasValue && value < channel.WarningLow.Value) return "Low";
        if (channel.WarningHigh.HasValue && value > channel.WarningHigh.Value) return "High";
        return "Normal";
    }
}
