using System.Windows.Controls;
using LineMonitor.Core.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace LineMonitor.Views;

public partial class SettingsView : UserControl
{
    public SetupViewModel Vm { get; }

    public SettingsView()
    {
        InitializeComponent();
        Vm = App.Services.GetRequiredService<SetupViewModel>();
        DataContext = Vm;
    }
}
