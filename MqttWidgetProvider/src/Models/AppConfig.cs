namespace MqttWidgetProvider.Models;

public sealed class AppConfig
{
    public BrokerConfig Broker { get; set; } = new();
    public List<ChannelDefinition> Channels { get; set; } = new();
}
