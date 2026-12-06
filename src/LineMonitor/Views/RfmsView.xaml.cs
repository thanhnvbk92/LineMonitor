using System.Windows.Controls;
using LineMonitor.Core.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace LineMonitor.Views;

public partial class RfmsView : UserControl
{
    public RfmsViewModel Vm { get; }

    public RfmsView()
    {
        InitializeComponent();
        Vm = App.Services.GetRequiredService<RfmsViewModel>();
        DataContext = Vm;
    }
}
