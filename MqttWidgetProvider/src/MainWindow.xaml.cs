using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MqttWidgetProvider.Pages;

namespace MqttWidgetProvider;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ContentFrame.Navigate(typeof(DashboardPage));
    }

    private void RootNav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            ContentFrame.Navigate(typeof(SettingsPage));
            return;
        }

        var tag = (args.SelectedItemContainer.Tag as string) ?? "dashboard";
        if (tag == "dashboard")
        {
            ContentFrame.Navigate(typeof(DashboardPage));
        }
    }
}
