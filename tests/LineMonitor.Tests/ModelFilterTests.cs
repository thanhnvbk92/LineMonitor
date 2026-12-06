using System.Collections.Generic;
using System.Linq;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Xunit;

namespace LineMonitor.Tests;

public class ModelFilterTests
{
    [Fact]
    public void ForLine_FiltersByStationGroups()
    {
        var stations = new List<StationDto> { new(10, 6, "ST01", 50), new(20, 7, "ST99", 99) };
        var models = new List<ModelDto> { new(1, "ABC", 50), new(2, "XYZ", 99), new(3, "NOGRP", null) };
        var result = ModelFilter.ForLine(models, stations, 6);
        Assert.Single(result);
        Assert.Equal("ABC", result[0].Name);
    }

    [Fact]
    public void ForLine_NoGroups_ReturnsAll()
    {
        var stations = new List<StationDto> { new(10, 6, "ST01", null) };
        var models = new List<ModelDto> { new(1, "ABC", 50), new(2, "XYZ", 99) };
        var result = ModelFilter.ForLine(models, stations, 6);
        Assert.Equal(2, result.Count);
    }
}
