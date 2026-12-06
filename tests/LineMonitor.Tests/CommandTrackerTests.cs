using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Xunit;

namespace LineMonitor.Tests;

public class CommandTrackerTests
{
    [Fact]
    public void MapStatus_RunningSuccessFailed()
    {
        var t = new CommandTracker();
        Assert.Equal(MachineCommandState.Running, t.MapStatus(new CommandReportDto("c1", "running", 0, null, false)));
        Assert.Equal(MachineCommandState.Done, t.MapStatus(new CommandReportDto("c1", "success", 100, null, false)));
        Assert.Equal(MachineCommandState.Failed, t.MapStatus(new CommandReportDto("c1", "failed", 0, "err", false)));
    }

    [Fact]
    public void MapStatus_SuccessSkipped_ReturnsSkipped()
    {
        var t = new CommandTracker();
        Assert.Equal(MachineCommandState.Skipped, t.MapStatus(new CommandReportDto("c1", "success", 100, null, true)));
    }

    [Fact]
    public void Resolve_UnknownId_ReturnsNull()
    {
        var t = new CommandTracker();
        t.Register("known", 100);
        Assert.Equal(100, t.Resolve("known"));
        Assert.Null(t.Resolve("nope"));
    }
}
