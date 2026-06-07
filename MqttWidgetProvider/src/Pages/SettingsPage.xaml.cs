using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MqttWidgetProvider.ViewModels;

namespace MqttWidgetProvider.Pages;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; }

    public SettingsPage()
    {
        InitializeComponent();
        ViewModel = App.HostInstance.Services.GetRequiredService<SettingsViewModel>();
        DataContext = ViewModel;
        PasswordBox.Password = ViewModel.Password ?? string.Empty;
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        ViewModel.Password = PasswordBox.Password;
    }
}
