using System.Windows;
using LineMonitor.Core.Services;
using LineMonitor.Core.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace LineMonitor;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow()
    {
        InitializeComponent();
        _vm = App.Services.GetRequiredService<MainViewModel>();
        DataContext = _vm;
        Loaded += async (_, _) =>
        {
            App.Services.GetRequiredService<IUpdateService>().CheckForUpdates();
            await _vm.RefreshAsync();
            await _vm.StartMonitoringAsync();
        };
    }

    private void OnSetupClick(object sender, RoutedEventArgs e)
    {
        var win = new SetupWindow { Owner = this };
        win.ShowDialog();
        if (win.SavedAndNeedsRestart)
            MessageBox.Show("Đã lưu cấu hình. Khởi động lại app để áp dụng.", "Line Monitor",
                MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
