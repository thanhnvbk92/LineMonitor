using System.Windows;
using System.Windows.Controls;
using LineMonitor.Core.Services;
using LineMonitor.Core.ViewModels;
using LineMonitor.Views;
using Microsoft.Extensions.DependencyInjection;

namespace LineMonitor;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly HomeView _home;
    private readonly SettingsView _settings;

    public MainWindow()
    {
        InitializeComponent();
        _vm = App.Services.GetRequiredService<MainViewModel>();
        DataContext = _vm;

        _home = new HomeView();          // kế thừa DataContext = MainViewModel
        _settings = new SettingsView();  // tự set DataContext = SetupViewModel
        ContentHost.Content = _home;

        Loaded += async (_, _) =>
        {
            App.Services.GetRequiredService<IUpdateService>().CheckForUpdates();
            await _vm.RefreshAsync();
            await _vm.StartMonitoringAsync();
        };
    }

    private void OnNavChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ContentHost == null) return;
        ContentHost.Content = NavList.SelectedIndex == 1 ? _settings : _home;
    }
}
