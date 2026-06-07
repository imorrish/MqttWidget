using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Windows.Widgets.Providers;
using MqttWidgetProvider.Models;
using MqttWidgetProvider.Services;
using System.Runtime.InteropServices;

namespace MqttWidgetProvider;

[ComVisible(true)]
[Guid("0F6B52D3-2103-4277-987D-463B1AA2E5D9")]
public sealed class WidgetProvider : IWidgetProvider
{
    private readonly AppConfig _config;
    private readonly WidgetStateStore _store;
    private readonly AdaptiveCardFactory _cards;
    private readonly Dictionary<string, string> _widgetInstanceToChannel = new(StringComparer.OrdinalIgnoreCase);

    public WidgetProvider()
    {
        var services = App.HostInstance?.Services ?? throw new InvalidOperationException("Host not initialized");
        _config = services.GetRequiredService<IOptions<AppConfig>>().Value;
        _store = services.GetRequiredService<WidgetStateStore>();
        _cards = services.GetRequiredService<AdaptiveCardFactory>();
    }

    public void Activate(WidgetContext widgetContext)
    {
        UpdateWidget(widgetContext);
    }

    public void CreateWidget(WidgetContext widgetContext)
    {
        var channel = ResolveChannel(widgetContext.DefinitionId);
        _widgetInstanceToChannel[widgetContext.Id] = channel.Id;
        UpdateWidget(widgetContext);
    }

    public void Deactivate(string widgetId) { }

    public void DeleteWidget(string widgetId, string customState)
    {
        _widgetInstanceToChannel.Remove(widgetId);
    }

    public void OnActionInvoked(WidgetActionInvokedArgs actionInvokedArgs)
    {
        // Extend here for manual refresh or drill-through actions if needed.
    }

    public void OnWidgetContextChanged(WidgetContextChangedArgs contextChangedArgs)
    {
        UpdateWidget(contextChangedArgs.WidgetContext);
    }

    private void UpdateWidget(WidgetContext context)
    {
        var channel = ResolveChannel(context.DefinitionId);
        var data = _store.Get(channel.Id);
        var templateJson = _cards.Build(channel, data);

        WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(context.Id)
        {
            Template = templateJson,
            Data = "{}",
            CustomState = channel.Id
        });
    }

    public Task RefreshChannelAsync(string channelId)
    {
        var widgetIds = _widgetInstanceToChannel
            .Where(kvp => string.Equals(kvp.Value, channelId, StringComparison.OrdinalIgnoreCase))
            .Select(kvp => kvp.Key)
            .ToList();

        var channel = _config.Channels.FirstOrDefault(c =>
            string.Equals(c.Id, channelId, StringComparison.OrdinalIgnoreCase));
        if (channel is null)
        {
            return Task.CompletedTask;
        }

        var data = _store.Get(channel.Id);
        var templateJson = _cards.Build(channel, data);

        foreach (var widgetId in widgetIds)
        {
            WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(widgetId)
            {
                Template = templateJson,
                Data = "{}",
                CustomState = channel.Id
            });
        }

        return Task.CompletedTask;
    }

    private ChannelDefinition ResolveChannel(string definitionId)
    {
        // Convention: manifest Definition Id == channel Id
        return _config.Channels.First(c => string.Equals(c.Id, definitionId, StringComparison.OrdinalIgnoreCase));
    }
}
