using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MqttWidgetProvider.Models;

namespace MqttWidgetProvider.ViewModels;

public partial class ChannelRowViewModel : ObservableObject
{
    private readonly Action<ChannelRowViewModel> _remove;
    private string _title = string.Empty;
    private string _topic = string.Empty;
    private string _displayType = "number";
    private string? _unit;
    private double? _min;
    private double? _max;

    public ChannelRowViewModel(ChannelDefinition model, Action<ChannelRowViewModel> remove)
    {
        Model = model;
        _remove = remove;
    }

    public ChannelDefinition Model { get; }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Topic
    {
        get => _topic;
        set => SetProperty(ref _topic, value);
    }

    public string DisplayType
    {
        get => _displayType;
        set => SetProperty(ref _displayType, value);
    }

    public string? Unit
    {
        get => _unit;
        set => SetProperty(ref _unit, value);
    }

    public double? Min
    {
        get => _min;
        set => SetProperty(ref _min, value);
    }

    public double? Max
    {
        get => _max;
        set => SetProperty(ref _max, value);
    }

    [RelayCommand]
    private void Remove() => _remove(this);

    public void LoadFromModel()
    {
        Title = Model.Title;
        Topic = Model.Topic;
        DisplayType = Model.DisplayType;
        Unit = Model.Unit;
        Min = Model.Min;
        Max = Model.Max;
    }

    public void SaveToModel()
    {
        Model.Title = Title;
        Model.Topic = Topic;
        Model.DisplayType = DisplayType;
        Model.Unit = Unit;
        Model.Min = Min;
        Model.Max = Max;
    }
}
