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

    // Thuộc tính hiển thị (tiếng Việt) cho binding ở DataGrid.
    public string OnlineText => IsOnline ? "● online" : "○ offline";
    public string StateText => CommandState switch
    {
        MachineCommandState.None => "— Chưa gửi",
        MachineCommandState.Sending => "⟳ Đã gửi",
        MachineCommandState.Running => "⟳ Đang chạy",
        MachineCommandState.Done => "✔ Xong",
        MachineCommandState.Failed => "✖ Lỗi",
        MachineCommandState.Skipped => "⊘ Bỏ qua",
        _ => string.Empty
    };
    public string UpdatedText => UpdatedAt?.ToString("HH:mm:ss") ?? "--";

    partial void OnIsOnlineChanged(bool value) => OnPropertyChanged(nameof(OnlineText));
    partial void OnCommandStateChanged(MachineCommandState value) => OnPropertyChanged(nameof(StateText));
    partial void OnUpdatedAtChanged(DateTime? value) => OnPropertyChanged(nameof(UpdatedText));
}
