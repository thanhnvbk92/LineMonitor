using System.Collections.Generic;
using System.Linq;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Xunit;

namespace LineMonitor.Tests;

public class LineTreeBuilderTests
{
    private static (List<LineDto> lines, List<StationDto> stations, List<ChannelDto> channels) Sample()
    {
        var lines = new List<LineDto> { new(6, "Line 6-1"), new(7, "Line 7-1") };
        var stations = new List<StationDto>
        {
            new(10, 6, "ST01"), new(11, 6, "ST02"), new(20, 7, "ST99")
        };
        var channels = new List<ChannelDto>
        {
            new(100, 10, 6, "CH01", "AA", "online"),
            new(101, 10, 6, "CH02", "BB", "offline"),
            new(102, 11, 6, "CH03", null, null),
            new(200, 20, 7, "CH99", "ZZ", "online"),
        };
        return (lines, stations, channels);
    }

    [Fact]
    public void Build_FiltersToConfiguredLineOnly()
    {
        var (lines, stations, channels) = Sample();
        var node = new LineTreeBuilder().Build(lines, stations, channels, 6);
        Assert.NotNull(node);
        Assert.Equal(6, node!.LineId);
        Assert.Equal(2, node.Stations.Count);
        var allMachines = node.Stations.SelectMany(s => s.Machines).ToList();
        Assert.Equal(3, allMachines.Count);
        Assert.DoesNotContain(allMachines, m => m.ChannelId == 200);
    }

    [Fact]
    public void Build_UnknownLine_ReturnsNull()
    {
        var (lines, stations, channels) = Sample();
        var node = new LineTreeBuilder().Build(lines, stations, channels, 999);
        Assert.Null(node);
    }
}
