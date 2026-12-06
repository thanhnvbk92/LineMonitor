using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LineMonitor.Core.Models;

/// <summary>Một dòng ở danh sách máy (panel phải): online + trạng thái lệnh.</summary>
public partial class MachineRow : ObservableObject
{
    public int ChannelId { get; }
    public string Station { get; }
    public string Name { get; }

    [ObservableProperty] private bool _isOnline;
    [ObservableProperty] private MachineCommandState _commandState = MachineCommandState.None;
    [ObservableProperty] private DateTime? _updatedAt;

    public MachineRow(int channelId, string station, string name, bool isOnline)
    {
        ChannelId = channelId;
        Station = station;
        Name = name;
        _isOnline = isOnline;
    }
}
