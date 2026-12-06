using System;
using System.IO;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Xunit;

namespace LineMonitor.Tests;

public class SetupStoreTests
{
    [Fact]
    public void SetupStore_LoadsLineAndUrls()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lm_cfg_{Guid.NewGuid():N}.json");
        File.WriteAllText(path, "{\"lineId\":6,\"apiBaseUrl\":\"http://srv:5000/\",\"hubUrl\":\"http://srv:5000/hubs/production\"}");
        try
        {
            var store = new SetupStore(path);
            Assert.True(store.IsLineConfigured);
            Assert.Equal(6, store.Current.LineId);
            Assert.Equal("http://srv:5000/", store.Current.ApiBaseUrl);
            Assert.Equal("http://srv:5000/hubs/production", store.Current.HubUrl);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void SetupStore_MissingLine_IsNotConfigured()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lm_cfg_missing_{Guid.NewGuid():N}.json");
        var store = new SetupStore(path);
        Assert.False(store.IsLineConfigured);
        Assert.Equal(0, store.Current.LineId);
    }
}
