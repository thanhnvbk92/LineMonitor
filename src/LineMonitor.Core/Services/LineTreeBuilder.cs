using System;
using System.Collections.Generic;
using System.Linq;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public sealed class LineTreeBuilder : ILineTreeBuilder
{
    public LineNode? Build(
        IReadOnlyList<LineDto> lines,
        IReadOnlyList<StationDto> stations,
        IReadOnlyList<ChannelDto> channels,
        int lineId)
    {
        var line = lines.FirstOrDefault(l => l.Id == lineId);
        if (line is null) return null;

        var node = new LineNode(line.Id, line.Name);
        foreach (var st in stations.Where(s => s.LineId == lineId)
                                    .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
        {
            var sn = new StationNode(st.Id, st.Name);
            foreach (var ch in channels.Where(c => c.StationId == st.Id)
                                        .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase))
                sn.Machines.Add(new MachineNode(ch.Id, ch.StationId, ch.Name));
            node.Stations.Add(sn);
        }
        return node;
    }
}
