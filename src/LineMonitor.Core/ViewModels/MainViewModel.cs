using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;

namespace LineMonitor.Core.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ISetupStore _setup;
    private readonly IPmApiClient _api;
    private readonly IProductionHubClient _hub;
    private readonly ICommandTracker _tracker;
    private readonly ILineTreeBuilder _treeBuilder;
    private readonly ILoggerService _logger;
    private readonly Action<Action> _dispatch;
    private readonly Dictionary<int, MachineRow> _rowByChannel = new();
    private readonly List<MachineNode> _subscribedNodes = new();

    public ObservableCollection<LineNode> Tree { get; } = new();
    public ObservableCollection<MachineRow> Machines { get; } = new();
    public ObservableCollection<MachineRow> SelectedMachines { get; } = new();
    public ObservableCollection<ModelDto> Models { get; } = new();

    [ObservableProperty] private ModelDto? _selectedModel;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private int _lineId;
    [ObservableProperty] private string _lineName = string.Empty;

    public MainViewModel(
        ISetupStore setup, IPmApiClient api, IProductionHubClient hub, ICommandTracker tracker,
        ILineTreeBuilder treeBuilder, ILoggerService logger, Action<Action>? dispatch = null)
    {
        _setup = setup;
        _api = api;
        _hub = hub;
        _tracker = tracker;
        _treeBuilder = treeBuilder;
        _logger = logger;
        _dispatch = dispatch ?? (a => a());

        _hub.CommandStatusReceived += OnCommandStatus;
        _hub.MachineOnlineChanged += OnMachineOnline;
        _hub.ConnectionChanged += on => _dispatch(() => IsConnected = on);

        LineId = _setup.Current.LineId;
    }

    public int OnlineCount => Machines.Count(m => m.IsOnline);
    public int MachineCount => Machines.Count;

    [RelayCommand]
    public async Task RefreshAsync()
    {
        if (!_setup.IsLineConfigured)
        {
            StatusMessage = "Chưa cấu hình line. Mở Setup để chọn line.";
            UnsubscribeNodes();
            Tree.Clear(); Machines.Clear(); SelectedMachines.Clear(); _rowByChannel.Clear();
            return;
        }

        try
        {
            var lines = await _api.GetLinesAsync();
            var stations = await _api.GetStationsAsync();
            var channels = await _api.GetChannelsAsync();
            var models = await _api.GetModelsAsync();
            var lineId = _setup.Current.LineId;

            UnsubscribeNodes();
            Tree.Clear(); Machines.Clear(); SelectedMachines.Clear(); _rowByChannel.Clear(); Models.Clear();
            foreach (var m in ModelFilter.ForLine(models, stations, lineId)) Models.Add(m);

            var node = _treeBuilder.Build(lines, stations, channels, lineId);
            if (node is null)
            {
                StatusMessage = $"Line {lineId} không tồn tại trên server.";
                return;
            }

            LineName = node.Name;
            LineId = node.LineId;
            Tree.Add(node);

            foreach (var st in node.Stations)
                foreach (var mc in st.Machines)
                {
                    var ch = channels.FirstOrDefault(c => c.Id == mc.ChannelId);
                    var row = new MachineRow(mc.ChannelId, st.Name, mc.Name, IsOnline(ch?.Status));
                    Machines.Add(row);
                    _rowByChannel[row.ChannelId] = row;
                }

            SubscribeMachineNodes(node);
            RebuildSelected();
            StatusMessage = $"Đã tải {Machines.Count} máy của {node.Name}.";
        }
        catch (Exception ex)
        {
            _logger.Error("Tải dữ liệu lỗi", ex);
            StatusMessage = "Lỗi tải dữ liệu: " + ex.Message;
        }
    }

    [RelayCommand]
    public async Task SendChangeModelAsync()
    {
        if (SelectedModel is null)
        {
            StatusMessage = "Chưa chọn model.";
            return;
        }

        var targets = TickedChannelIds();
        if (targets.Count == 0)
        {
            StatusMessage = "Chưa tick máy nào để đổi model.";
            return;
        }

        foreach (var channelId in targets)
        {
            if (!_rowByChannel.TryGetValue(channelId, out var row)) continue;
            row.CommandState = MachineCommandState.Sending;
            row.UpdatedAt = DateTime.Now;

            var res = await _api.SendModelChangeAsync(channelId, SelectedModel.Name);
            if (res.Ok && !string.IsNullOrEmpty(res.CommandId))
            {
                _tracker.Register(res.CommandId!, channelId);
            }
            else
            {
                row.CommandState = MachineCommandState.Failed;
                row.UpdatedAt = DateTime.Now;
                _logger.Warn($"Gửi đổi model máy {channelId} lỗi: {res.Error}");
            }
        }

        StatusMessage = $"Đã gửi đổi model '{SelectedModel.Name}' cho {targets.Count} máy.";
    }

    public async Task StartMonitoringAsync()
    {
        if (!_setup.IsLineConfigured) return;
        try { await _hub.StartAsync(_setup.Current.LineId); }
        catch (Exception ex) { _logger.Error("Khởi động theo dõi lỗi", ex); }
    }

    private List<int> TickedChannelIds()
    {
        var list = new List<int>();
        foreach (var line in Tree)
            foreach (var st in line.Stations)
                foreach (var mc in st.Machines)
                    if (mc.IsChecked) list.Add(mc.ChannelId);
        return list;
    }

    private void OnCommandStatus(CommandReportDto dto)
    {
        var channelId = _tracker.Resolve(dto.CommandId);
        if (channelId is null) return; // lệnh không phải của app này
        _dispatch(() =>
        {
            if (_rowByChannel.TryGetValue(channelId.Value, out var row))
            {
                row.CommandState = _tracker.MapStatus(dto);
                row.UpdatedAt = DateTime.Now;
            }
        });
    }

    private void OnMachineOnline(int channelId, bool online)
        => _dispatch(() =>
        {
            if (_rowByChannel.TryGetValue(channelId, out var row))
            {
                row.IsOnline = online;
                OnPropertyChanged(nameof(OnlineCount));
            }
        });

    private void UnsubscribeNodes()
    {
        foreach (var n in _subscribedNodes) n.PropertyChanged -= OnMachineNodeChanged;
        _subscribedNodes.Clear();
    }

    private void SubscribeMachineNodes(LineNode node)
    {
        foreach (var st in node.Stations)
            foreach (var mc in st.Machines)
            {
                mc.PropertyChanged += OnMachineNodeChanged;
                _subscribedNodes.Add(mc);
            }
    }

    private void OnMachineNodeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MachineNode.IsChecked))
            _dispatch(RebuildSelected);
    }

    private void RebuildSelected()
    {
        SelectedMachines.Clear();
        foreach (var line in Tree)
            foreach (var st in line.Stations)
                foreach (var mc in st.Machines)
                    if (mc.IsChecked && _rowByChannel.TryGetValue(mc.ChannelId, out var row))
                        SelectedMachines.Add(row);
    }

    private static bool IsOnline(string? status)
        => string.Equals(status, "online", StringComparison.OrdinalIgnoreCase);
}
