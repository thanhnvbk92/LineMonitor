using System.Windows;

namespace LineMonitor;

public partial class SetupWindow : Window
{
    public SetupWindow()
    {
        InitializeComponent();
        SettingsPart.Vm.RequestClose += () => Dispatcher.Invoke(Close);
    }
}
