using LineMonitor.Core.Models;
using Xunit;

namespace LineMonitor.Tests;

public class CheckboxCascadeTests
{
    [Fact]
    public void UncheckLine_UnchecksAllMachines()
    {
        var line = new LineNode(6, "L6");
        var st = new StationNode(10, "ST01");
        st.Machines.Add(new MachineNode(100, 10, "CH01"));
        st.Machines.Add(new MachineNode(101, 10, "CH02"));
        line.Stations.Add(st);

        line.IsChecked = false;

        Assert.False(st.IsChecked);
        Assert.All(st.Machines, m => Assert.False(m.IsChecked));
    }
}
