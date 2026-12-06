using System.Windows;
using LineMonitor.Core.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace LineMonitor;

public partial class SetupWindow : Window
{
    private readonly SetupViewModel _vm;

    public bool SavedAndNeedsRestart { get; private set; }

    public SetupWindow()
    {
        InitializeComponent();
        _vm = App.Services.GetRequiredService<SetupViewModel>();
        DataContext = _vm;
        _vm.RequestClose += () =>
        {
            SavedAndNeedsRestart = _vm.Saved;
            Close();
        };
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
