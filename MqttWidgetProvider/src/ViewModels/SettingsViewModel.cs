using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Options;
using MqttWidgetProvider.Models;
using MqttWidgetProvider.Services;

namespace MqttWidgetProvider.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppConfig _config;
    private readonly ConfigSaveScheduler _saveScheduler;
    private string _brokerHost = string.Empty;
    private int _brokerPort = 1883;
    private string _clientId = "mqtt-widget-provider";
    private string? _username;
    private string? _password;
    private bool _useTls;
    private bool _validateServerCertificate = true;
    private string? _caCertificatePath;
    private int _keepAliveSeconds = 30;
    private int _reconnectDelaySeconds = 5;
    private int _applyModeIndex;

    public ObservableCollection<ChannelRowViewModel> Channels { get; } = new();

    public SettingsViewModel(IOptions<AppConfig> options, ConfigSaveScheduler saveScheduler)
    {
        _config = options.Value;
        _saveScheduler = saveScheduler;

        BrokerHost = _config.Broker.Host;
        BrokerPort = _config.Broker.Port;
        ClientId = _config.Broker.ClientId;
        Username = _config.Broker.Username;
        Password = _config.Broker.Password;
        UseTls = _config.Broker.UseTls;
        KeepAliveSeconds = _config.Broker.KeepAliveSeconds;
        ReconnectDelaySeconds = _config.Broker.ReconnectDelaySeconds;

        foreach (var channel in _config.Channels)
        {
            var row = new ChannelRowViewModel(channel, RemoveChannel);
            row.LoadFromModel();
            row.PropertyChanged += (_, __) => ScheduleSave();
            Channels.Add(row);
        }

        PropertyChanged += (_, __) => ScheduleSave();
    }

    public string BrokerHost
    {
        get => _brokerHost;
        set => SetProperty(ref _brokerHost, value);
    }

    public int BrokerPort
    {
        get => _brokerPort;
        set => SetProperty(ref _brokerPort, value);
    }

    public string ClientId
    {
        get => _clientId;
        set => SetProperty(ref _clientId, value);
    }

    public string? Username
    {
        get => _username;
        set => SetProperty(ref _username, value);
    }

    public string? Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public bool UseTls
    {
        get => _useTls;
        set => SetProperty(ref _useTls, value);
    }

    public bool ValidateServerCertificate
    {
        get => _validateServerCertificate;
        set => SetProperty(ref _validateServerCertificate, value);
    }

    public string? CaCertificatePath
    {
        get => _caCertificatePath;
        set => SetProperty(ref _caCertificatePath, value);
    }

    public int KeepAliveSeconds
    {
        get => _keepAliveSeconds;
        set => SetProperty(ref _keepAliveSeconds, value);
    }

    public int ReconnectDelaySeconds
    {
        get => _reconnectDelaySeconds;
        set => SetProperty(ref _reconnectDelaySeconds, value);
    }

    public int ApplyModeIndex
    {
        get => _applyModeIndex;
        set => SetProperty(ref _applyModeIndex, value);
    }

    [RelayCommand]
    private void AddChannel()
    {
        var model = new ChannelDefinition
        {
            Id = Guid.NewGuid().ToString("N"),
            Title = "New Channel",
            Topic = "example/topic",
            DisplayType = "number"
        };

        _config.Channels.Add(model);
        var row = new ChannelRowViewModel(model, RemoveChannel);
        row.LoadFromModel();
        row.PropertyChanged += (_, __) => ScheduleSave();
        Channels.Add(row);
        ScheduleSave();
    }

    private void RemoveChannel(ChannelRowViewModel row)
    {
        Channels.Remove(row);
        _config.Channels.Remove(row.Model);
        ScheduleSave();
    }

    private void ScheduleSave()
    {
        ApplyToConfig();
        _saveScheduler.Schedule(_config);
    }

    private void ApplyToConfig()
    {
        _config.Broker.Host = BrokerHost;
        _config.Broker.Port = BrokerPort;
        _config.Broker.ClientId = ClientId;
        _config.Broker.Username = Username;
        _config.Broker.Password = Password;
        _config.Broker.UseTls = UseTls;
        _config.Broker.KeepAliveSeconds = KeepAliveSeconds;
        _config.Broker.ReconnectDelaySeconds = ReconnectDelaySeconds;

        foreach (var row in Channels)
        {
            row.SaveToModel();
        }
    }
}
