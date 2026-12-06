using System.Collections.Generic;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public interface ILineTreeBuilder
{
    LineNode? Build(
        IReadOnlyList<LineDto> lines,
        IReadOnlyList<StationDto> stations,
        IReadOnlyList<ChannelDto> channels,
        int lineId);
}
