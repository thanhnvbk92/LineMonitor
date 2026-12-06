using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LineMonitor.Core.Models;

public partial class MachineNode : ObservableObject
{
    public int ChannelId { get; }
    public int StationId { get; }
    public string Name { get; }

    [ObservableProperty] private bool _isChecked = true;

    public MachineNode(int channelId, int stationId, string name)
    {
        ChannelId = channelId;
        StationId = stationId;
        Name = name;
    }
}

public partial class StationNode : ObservableObject
{
    public int StationId { get; }
    public string Name { get; }
    public ObservableCollection<MachineNode> Machines { get; } = new();

    [ObservableProperty] private bool _isChecked = true;

    public StationNode(int stationId, string name)
    {
        StationId = stationId;
        Name = name;
    }

    partial void OnIsCheckedChanged(bool value)
    {
        foreach (var m in Machines) m.IsChecked = value;
    }
}

public partial class LineNode : ObservableObject
{
    public int LineId { get; }
    public string Name { get; }
    public ObservableCollection<StationNode> Stations { get; } = new();

    [ObservableProperty] private bool _isChecked = true;

    public LineNode(int lineId, string name)
    {
        LineId = lineId;
        Name = name;
    }

    partial void OnIsCheckedChanged(bool value)
    {
        foreach (var s in Stations) s.IsChecked = value;
    }
}
