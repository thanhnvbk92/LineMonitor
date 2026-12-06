using System.Text.Json;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

/// <summary>Parse tolerant các payload từ ProductionHub (shape biến thể).</summary>
public static class HubPayloadParser
{
    public static bool TryParseCommandReport(JsonElement e, out CommandReportDto dto)
    {
        dto = new CommandReportDto(string.Empty, string.Empty, 0, null, false);
        var cmdId = GetString(e, "command_id") ?? GetString(e, "commandId");
        if (string.IsNullOrEmpty(cmdId)) return false;

        var status = GetString(e, "status") ?? string.Empty;
        var progress = TryGetInt(e, "progress") ?? 0;
        var error = GetString(e, "error");
        var skipped = false;
        if (e.TryGetProperty("result", out var r) && r.ValueKind == JsonValueKind.Object)
            skipped = GetBool(r, "skipped") ?? false;

        dto = new CommandReportDto(cmdId!, status, progress, error, skipped);
        return true;
    }

    public static bool TryParseMachineStatus(JsonElement e, out int channelId, out bool online)
    {
        channelId = 0;
        online = false;
        var node = e;
        if (e.TryGetProperty("machine", out var m) && m.ValueKind == JsonValueKind.Object)
            node = m;

        var cid = TryGetInt(node, "channelId") ?? TryGetInt(node, "channel_id");
        if (cid is null || cid.Value <= 0) return false;

        channelId = cid.Value;
        online = GetBool(node, "isOnline") ?? GetBool(node, "is_online") ?? GetBool(node, "isConnected") ?? false;
        return true;
    }

    private static string? GetString(JsonElement e, string name)
        => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static bool? GetBool(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }

    private static int? TryGetInt(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n)) return n;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out var s)) return s;
        return null;
    }
}
