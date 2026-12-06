using System;
using System.Threading;
using System.Threading.Tasks;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using LineMonitor.Core.ViewModels;
using Xunit;

namespace LineMonitor.Tests;

public class RfmsViewModelTests
{
    private sealed class NullLogger : ILoggerService
    {
        public void Info(string m) { }
        public void Warn(string m) { }
        public void Error(string m, Exception? ex = null) { }
    }

    private sealed class FakeApi : IRfmsApiService
    {
        public int GetCalls;
        public int UnlockCalls;
        public Task<PidResult> GetPidStatusAsync(string pid, CancellationToken ct = default)
        {
            GetCalls++;
            return Task.FromResult(new PidResult { Pid = pid, Method = "GET", IsSuccess = true, Message = "Normal" });
        }
        public Task<PidResult> UnlockPidAsync(string pid, CancellationToken ct = default)
        {
            UnlockCalls++;
            return Task.FromResult(new PidResult { Pid = pid, Method = "PUT", IsSuccess = true, Message = "unlocked" });
        }
    }

    private static RfmsViewModel Make(FakeApi api)
        => new(api, new NullLogger(), new PidExportService(new NullLogger()), a => a());

    [Fact]
    public async Task CheckStatus_PopulatesResults_ForEachUniquePid()
    {
        var api = new FakeApi();
        var vm = Make(api);
        vm.PidInputText = "P1, P2; P1\nP3";

        await vm.CheckStatusCommand.ExecuteAsync(null);

        Assert.Equal(3, api.GetCalls);
        Assert.Equal(3, vm.PidResults.Count);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Unlock_CallsUnlockForEachPid()
    {
        var api = new FakeApi();
        var vm = Make(api);
        vm.PidInputText = "P1 P2";

        await vm.UnlockCommand.ExecuteAsync(null);

        Assert.Equal(2, api.UnlockCalls);
        Assert.Equal(2, vm.PidResults.Count);
    }

    [Fact]
    public async Task CheckStatus_EmptyInput_SetsWarningStatus()
    {
        var api = new FakeApi();
        var vm = Make(api);
        vm.PidInputText = "   ";

        await vm.CheckStatusCommand.ExecuteAsync(null);

        Assert.Equal(0, api.GetCalls);
        Assert.Contains("ít nhất một PID", vm.StatusMessage);
    }

    [Fact]
    public void Clear_ResetsInputAndResults()
    {
        var vm = Make(new FakeApi());
        vm.PidResults.Add(new PidResult { Pid = "X" });
        vm.PidInputText = "abc";

        vm.ClearInputsCommand.Execute(null);

        Assert.Equal(string.Empty, vm.PidInputText);
        Assert.Empty(vm.PidResults);
    }
}
