using System;
using System.Text.Json;
using System.Threading.Tasks;
using LineMonitor.Core.Models;
using Microsoft.AspNetCore.SignalR.Client;

namespace LineMonitor.Core.Services;

/// <summary>Kết nối ProductionHub, join nhóm Line, phát sự kiện online + trạng thái lệnh.</summary>
public sealed class ProductionHubClient : IProductionHubClient, IAsyncDisposable
{
    private readonly string _hubUrl;
    private readonly ILoggerService _logger;
    private HubConnection? _conn;
    private int _lineId;

    public event Action<int, bool>? MachineOnlineChanged;
    public event Action<CommandReportDto>? CommandStatusReceived;
    public event Action<bool>? ConnectionChanged;

    public ProductionHubClient(string hubUrl, ILoggerService logger)
    {
        _hubUrl = hubUrl;
        _logger = logger;
    }

    public async Task StartAsync(int lineId)
    {
        _lineId = lineId;
        _conn = new HubConnectionBuilder()
            .WithUrl(_hubUrl)
            .WithAutomaticReconnect()
            .Build();

        _conn.On<JsonElement>("ReceiveMachineStatusChanged", e =>
        {
            try
            {
                if (HubPayloadParser.TryParseMachineStatus(e, out var channelId, out var online))
                    MachineOnlineChanged?.Invoke(channelId, online);
            }
            catch (Exception ex) { _logger.Error("Parse machine status lỗi", ex); }
        });

        _conn.On<JsonElement>("ReceiveCommandStatus", e =>
        {
            try
            {
                if (HubPayloadParser.TryParseCommandReport(e, out var dto))
                    CommandStatusReceived?.Invoke(dto);
            }
            catch (Exception ex) { _logger.Error("Parse command status lỗi", ex); }
        });

        _conn.Reconnecting += _ => { ConnectionChanged?.Invoke(false); return Task.CompletedTask; };
        _conn.Reconnected += async _ => { ConnectionChanged?.Invoke(true); await SubscribeAsync(); };
        _conn.Closed += _ => { ConnectionChanged?.Invoke(false); return Task.CompletedTask; };

        await _conn.StartAsync();
        ConnectionChanged?.Invoke(true);
        await SubscribeAsync();
        _logger.Info($"ProductionHub đã kết nối, theo dõi line {_lineId}.");
    }

    private async Task SubscribeAsync()
    {
        if (_conn is null) return;
        try { await _conn.InvokeAsync("SubscribeLine", _lineId); }
        catch (Exception ex) { _logger.Error("SubscribeLine lỗi", ex); }
    }

    public async Task StopAsync()
    {
        if (_conn is null) return;
        try
        {
            await _conn.InvokeAsync("LeaveLine", _lineId);
            await _conn.StopAsync();
            await _conn.DisposeAsync();
        }
        catch { /* đang tắt, bỏ qua */ }
        _conn = null;
    }

    public async ValueTask DisposeAsync() => await StopAsync();
}
