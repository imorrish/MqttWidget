using System.Globalization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Protocol;
using MqttWidgetProvider.Models;

namespace MqttWidgetProvider.Services;

public sealed class MqttMonitorService : BackgroundService
{
    private readonly AppConfig _config;
    private readonly WidgetStateStore _store;
    private readonly WidgetProvider _widgetProvider;
    private readonly ILogger<MqttMonitorService> _logger;
    private readonly IMqttClient _client;

    public MqttMonitorService(
        IOptions<AppConfig> options,
        WidgetStateStore store,
        WidgetProvider widgetProvider,
        ILogger<MqttMonitorService> logger)
    {
        _config = options.Value;
        _store = store;
        _widgetProvider = widgetProvider;
        _logger = logger;
        _client = new MqttClientFactory().CreateMqttClient();

        _client.ConnectedAsync += OnConnectedAsync;
        _client.DisconnectedAsync += OnDisconnectedAsync;
        _client.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(_config.Broker.Host))
        {
            _logger.LogWarning("MQTT broker host is empty. Monitor is idle.");
            return;
        }

        if (_config.Channels.Count == 0)
        {
            _logger.LogWarning("No channels configured. MQTT monitor is idle.");
            return;
        }

        var options = BuildClientOptions();
        var reconnectDelay = TimeSpan.FromSeconds(Math.Max(1, _config.Broker.ReconnectDelaySeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_client.IsConnected)
                {
                    _logger.LogInformation("Connecting to MQTT broker {Host}:{Port}", _config.Broker.Host, _config.Broker.Port);
                    await _client.ConnectAsync(options, stoppingToken);
                }

                await Task.Delay(reconnectDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MQTT monitor loop error; retrying in {DelaySeconds}s", reconnectDelay.TotalSeconds);
                await Task.Delay(reconnectDelay, stoppingToken);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_client.IsConnected)
            {
                await _client.DisconnectAsync(cancellationToken: cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to disconnect MQTT client cleanly.");
        }

        await base.StopAsync(cancellationToken);
    }

    private MqttClientOptions BuildClientOptions()
    {
        var builder = new MqttClientOptionsBuilder()
            .WithClientId(string.IsNullOrWhiteSpace(_config.Broker.ClientId)
                ? $"mqtt-widget-provider-{Environment.ProcessId}"
                : _config.Broker.ClientId)
            .WithTcpServer(_config.Broker.Host, _config.Broker.Port)
            .WithKeepAlivePeriod(TimeSpan.FromSeconds(Math.Max(5, _config.Broker.KeepAliveSeconds)));

        if (!string.IsNullOrWhiteSpace(_config.Broker.Username))
        {
            builder = builder.WithCredentials(_config.Broker.Username, _config.Broker.Password ?? string.Empty);
        }

        if (_config.Broker.UseTls)
        {
            builder = builder.WithTlsOptions(static tls => tls.UseTls());
        }

        return builder.Build();
    }

    private async Task OnConnectedAsync(MqttClientConnectedEventArgs _)
    {
        var topics = _config.Channels
            .Select(c => c.Topic)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (topics.Length == 0)
        {
            _logger.LogWarning("Connected to MQTT broker but no topics are configured.");
            return;
        }

        var subscribeBuilder = new MqttClientSubscribeOptionsBuilder();
        foreach (var topic in topics)
        {
            subscribeBuilder.WithTopicFilter(topic, MqttQualityOfServiceLevel.AtMostOnce, false, false, MqttRetainHandling.SendAtSubscribe);
        }

        await _client.SubscribeAsync(subscribeBuilder.Build(), CancellationToken.None);
        _logger.LogInformation("Subscribed to {TopicCount} MQTT topic(s).", topics.Length);
    }

    private Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs args)
    {
        _logger.LogWarning("Disconnected from MQTT broker. Reason: {Reason}", args.ReasonString ?? "n/a");
        return Task.CompletedTask;
    }

    private Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs args)
    {
        var topic = args.ApplicationMessage.Topic;
        if (string.IsNullOrWhiteSpace(topic))
        {
            return Task.CompletedTask;
        }

        var payload = args.ApplicationMessage.ConvertPayloadToString() ?? string.Empty;
        var matchingChannels = _config.Channels
            .Where(c => string.Equals(c.Topic, topic, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matchingChannels.Count == 0)
        {
            return Task.CompletedTask;
        }

        if (_config.Broker.EnableMessageDebugLogging)
        {
            _logger.LogDebug(
                "MQTT message received. Topic: {Topic}, Payload: {Payload}, ChannelCount: {ChannelCount}",
                topic,
                payload,
                matchingChannels.Count);
        }

        var numeric = TryParseNumeric(payload);
        var boolean = TryParseBoolean(payload);

        foreach (var channel in matchingChannels)
        {
            _store.Set(new ChannelValue
            {
                ChannelId = channel.Id,
                RawPayload = payload,
                Timestamp = DateTimeOffset.UtcNow,
                NumericValue = numeric,
                BooleanValue = boolean
            });

            _ = _widgetProvider.RefreshChannelAsync(channel.Id);
        }

        return Task.CompletedTask;
    }

    private static double? TryParseNumeric(string payload)
    {
        if (double.TryParse(payload, NumberStyles.Float, CultureInfo.InvariantCulture, out var invariant))
        {
            return invariant;
        }

        if (double.TryParse(payload, NumberStyles.Float, CultureInfo.CurrentCulture, out var current))
        {
            return current;
        }

        return null;
    }

    private static bool? TryParseBoolean(string payload)
    {
        var normalized = payload.Trim().ToLowerInvariant();
        return normalized switch
        {
            "1" or "true" or "on" => true,
            "0" or "false" or "off" => false,
            _ => null
        };
    }
}
