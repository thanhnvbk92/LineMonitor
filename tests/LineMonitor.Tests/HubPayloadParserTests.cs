using System.Text.Json;
using LineMonitor.Core.Services;
using Xunit;

namespace LineMonitor.Tests;

public class HubPayloadParserTests
{
    private static JsonElement El(string json) => JsonDocument.Parse(json).RootElement;

    [Fact]
    public void CommandReport_SuccessSkipped()
    {
        var ok = HubPayloadParser.TryParseCommandReport(
            El("{\"command_id\":\"c1\",\"status\":\"success\",\"progress\":100,\"result\":{\"skipped\":true,\"reason\":\"X\"},\"error\":null,\"channel_id\":5}"),
            out var dto);
        Assert.True(ok);
        Assert.Equal("c1", dto.CommandId);
        Assert.Equal("success", dto.Status);
        Assert.Equal(100, dto.Progress);
        Assert.True(dto.Skipped);
    }

    [Fact]
    public void CommandReport_Failed_NoResult()
    {
        var ok = HubPayloadParser.TryParseCommandReport(
            El("{\"command_id\":\"c2\",\"status\":\"failed\",\"progress\":100,\"result\":null,\"error\":\"boom\"}"),
            out var dto);
        Assert.True(ok);
        Assert.Equal("failed", dto.Status);
        Assert.Equal("boom", dto.Error);
        Assert.False(dto.Skipped);
    }

    [Fact]
    public void CommandReport_NoCommandId_ReturnsFalse()
    {
        var ok = HubPayloadParser.TryParseCommandReport(El("{\"status\":\"running\"}"), out _);
        Assert.False(ok);
    }

    [Fact]
    public void MachineStatus_MachineWrapper()
    {
        var ok = HubPayloadParser.TryParseMachineStatus(
            El("{\"legacy\":{\"x\":1},\"machine\":{\"channelId\":5,\"isOnline\":true}}"),
            out var channelId, out var online);
        Assert.True(ok);
        Assert.Equal(5, channelId);
        Assert.True(online);
    }

    [Fact]
    public void MachineStatus_LegacyStringChannel()
    {
        var ok = HubPayloadParser.TryParseMachineStatus(
            El("{\"mac_address\":\"AA\",\"channel_id\":\"7\",\"is_online\":false}"),
            out var channelId, out var online);
        Assert.True(ok);
        Assert.Equal(7, channelId);
        Assert.False(online);
    }

    [Fact]
    public void MachineStatus_NoChannel_ReturnsFalse()
    {
        var ok = HubPayloadParser.TryParseMachineStatus(El("{\"mac_address\":\"AA\"}"), out _, out _);
        Assert.False(ok);
    }
}
