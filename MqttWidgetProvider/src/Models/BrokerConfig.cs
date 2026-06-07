namespace MqttWidgetProvider.Models;

public sealed class BrokerConfig
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 1883;
    public bool UseTls { get; set; }
    public bool EnableMessageDebugLogging { get; set; }
    public string ClientId { get; set; } = "mqtt-widget-provider";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public int KeepAliveSeconds { get; set; } = 30;
    public int ReconnectDelaySeconds { get; set; } = 5;
}
