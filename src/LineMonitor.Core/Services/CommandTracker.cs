using System;
using System.Collections.Concurrent;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public sealed class CommandTracker : ICommandTracker
{
    private readonly ConcurrentDictionary<string, int> _map = new();

    public void Register(string commandId, int channelId) => _map[commandId] = channelId;

    public int? Resolve(string commandId)
        => _map.TryGetValue(commandId, out var channelId) ? channelId : null;

    public MachineCommandState MapStatus(CommandReportDto report)
        => report.Status?.ToLowerInvariant() switch
        {
            "running" => MachineCommandState.Running,
            "success" => report.Skipped ? MachineCommandState.Skipped : MachineCommandState.Done,
            "failed" => MachineCommandState.Failed,
            _ => MachineCommandState.None
        };
}
