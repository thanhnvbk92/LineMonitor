using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using LineMonitor.Core.ViewModels;
using Xunit;

namespace LineMonitor.Tests;

public class MainViewModelTests
{
    private sealed class FakeApi : IPmApiClient
    {
        public List<LineDto> Lines = new() { new(6, "Line 6") };
        public List<StationDto> Stations = new() { new(10, 6, "ST01", 50) };
        public List<ChannelDto> Channels = new()
        {
            new(100, 10, 6, "CH01", "AA", "online"),
            new(101, 10, 6, "CH02", "BB", "offline")
        };
        public List<ModelDto> Models = new() { new(1, "ABC", 50), new(2, "XYZ", 99) };
        public List<(int ch, string model)> Sent = new();
        public Func<int, SendResult>? SendBehavior;

        public Task<IReadOnlyList<LineDto>> GetLinesAsync(CancellationToken ct = default) => Task.FromResult((IReadOnlyList<LineDto>)Lines);
        public Task<IReadOnlyList<StationDto>> GetStationsAsync(CancellationToken ct = default) => Task.FromResult((IReadOnlyList<StationDto>)Stations);
        public Task<IReadOnlyList<ChannelDto>> GetChannelsAsync(CancellationToken ct = default) => Task.FromResult((IReadOnlyList<ChannelDto>)Channels);
        public Task<IReadOnlyList<ModelDto>> GetModelsAsync(CancellationToken ct = default) => Task.FromResult((IReadOnlyList<ModelDto>)Models);
        public Task<SendResult> SendModelChangeAsync(int channelId, string modelName, CancellationToken ct = default)
        {
            Sent.Add((channelId, modelName));
            return Task.FromResult(SendBehavior?.Invoke(channelId) ?? new SendResult(true, "cmd" + channelId, null));
        }
    }

    private sealed class FakeHub : IProductionHubClient
    {
        public event Action<int, bool>? MachineOnlineChanged;
        public event Action<CommandReportDto>? CommandStatusReceived;
        public event Action<bool>? ConnectionChanged;
        public Task StartAsync(int lineId) => Task.CompletedTask;
        public Task StopAsync() => Task.CompletedTask;
        public void FireStatus(CommandReportDto d) => CommandStatusReceived?.Invoke(d);
        public void FireOnline(int ch, bool on) => MachineOnlineChanged?.Invoke(ch, on);
    }

    private sealed class FakeSetup : ISetupStore
    {
        private AppConfig _cfg;
        public FakeSetup(int lineId) => _cfg = new AppConfig(lineId, "http://x/", "http://x/h");
        public AppConfig Current => _cfg;
        public bool IsLineConfigured => _cfg.LineId > 0;
        public void Save(AppConfig cfg) => _cfg = cfg;
    }

    private sealed class NullLogger : ILoggerService
    {
        public void Info(string m) { }
        public void Warn(string m) { }
        public void Error(string m, Exception? ex = null) { }
    }

    private static MainViewModel Make(FakeApi api, FakeHub hub, out ICommandTracker tracker, int lineId = 6)
    {
        tracker = new CommandTracker();
        return new MainViewModel(new FakeSetup(lineId), api, hub, tracker, new LineTreeBuilder(), new NullLogger(), a => a());
    }

    [Fact]
    public async Task Refresh_LoadsTreeAndMachines()
    {
        var vm = Make(new FakeApi(), new FakeHub(), out _);
        await vm.RefreshAsync();
        Assert.Single(vm.Tree);
        Assert.Equal(2, vm.Machines.Count);
        Assert.True(vm.Machines.First(r => r.ChannelId == 100).IsOnline);
        Assert.False(vm.Machines.First(r => r.ChannelId == 101).IsOnline);
    }

    [Fact]
    public async Task Send_TickedMachines_RegistersEachCommandId()
    {
        var vm = Make(new FakeApi(), new FakeHub(), out var tracker);
        await vm.RefreshAsync();
        vm.SelectedModel = vm.Models[0];
        await vm.SendChangeModelAsync();
        Assert.Equal(100, tracker.Resolve("cmd100"));
        Assert.Equal(101, tracker.Resolve("cmd101"));
        Assert.All(vm.Machines, r => Assert.Equal(MachineCommandState.Sending, r.CommandState));
    }

    [Fact]
    public async Task Send_Failure_SetsFailed()
    {
        var api = new FakeApi { SendBehavior = ch => ch == 101 ? new SendResult(false, null, "409") : new SendResult(true, "cmd" + ch, null) };
        var vm = Make(api, new FakeHub(), out _);
        await vm.RefreshAsync();
        vm.SelectedModel = vm.Models[0];
        await vm.SendChangeModelAsync();
        Assert.Equal(MachineCommandState.Failed, vm.Machines.First(r => r.ChannelId == 101).CommandState);
        Assert.Equal(MachineCommandState.Sending, vm.Machines.First(r => r.ChannelId == 100).CommandState);
    }

    [Fact]
    public async Task ApplyReport_UpdatesCorrectRow()
    {
        var hub = new FakeHub();
        var vm = Make(new FakeApi(), hub, out _);
        await vm.RefreshAsync();
        vm.SelectedModel = vm.Models[0];
        await vm.SendChangeModelAsync();
        hub.FireStatus(new CommandReportDto("cmd100", "success", 100, null, false));
        Assert.Equal(MachineCommandState.Done, vm.Machines.First(r => r.ChannelId == 100).CommandState);
        Assert.Equal(MachineCommandState.Sending, vm.Machines.First(r => r.ChannelId == 101).CommandState);
    }

    [Fact]
    public async Task ApplyReport_UnknownId_NoChange()
    {
        var hub = new FakeHub();
        var vm = Make(new FakeApi(), hub, out _);
        await vm.RefreshAsync();
        hub.FireStatus(new CommandReportDto("nope", "success", 100, null, false));
        Assert.All(vm.Machines, r => Assert.Equal(MachineCommandState.None, r.CommandState));
    }

    [Fact]
    public async Task ApplyReport_Skipped_SetsSkipped()
    {
        var hub = new FakeHub();
        var vm = Make(new FakeApi(), hub, out _);
        await vm.RefreshAsync();
        vm.SelectedModel = vm.Models[0];
        await vm.SendChangeModelAsync();
        hub.FireStatus(new CommandReportDto("cmd100", "success", 100, null, true));
        Assert.Equal(MachineCommandState.Skipped, vm.Machines.First(r => r.ChannelId == 100).CommandState);
    }

    [Fact]
    public async Task NotConfigured_NoLoad()
    {
        var vm = Make(new FakeApi(), new FakeHub(), out _, lineId: 0);
        await vm.RefreshAsync();
        Assert.Empty(vm.Tree);
        Assert.Empty(vm.Machines);
        Assert.False(string.IsNullOrEmpty(vm.StatusMessage));
    }

    [Fact]
    public async Task Refresh_FiltersModelsToLineGroups()
    {
        var vm = Make(new FakeApi(), new FakeHub(), out _);
        await vm.RefreshAsync();
        Assert.Single(vm.Models);
        Assert.Equal("ABC", vm.Models[0].Name);
    }

    [Fact]
    public async Task SelectedMachines_ReflectsTicks()
    {
        var vm = Make(new FakeApi(), new FakeHub(), out _);
        await vm.RefreshAsync();
        Assert.Equal(2, vm.SelectedMachines.Count);

        var mc = vm.Tree[0].Stations[0].Machines.First(m => m.ChannelId == 101);
        mc.IsChecked = false;

        Assert.Single(vm.SelectedMachines);
        Assert.Equal(100, vm.SelectedMachines[0].ChannelId);
    }
}
