using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public interface IPmApiClient
{
    Task<IReadOnlyList<LineDto>> GetLinesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<StationDto>> GetStationsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ChannelDto>> GetChannelsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ModelDto>> GetModelsAsync(CancellationToken ct = default);

    /// <summary>Gửi lệnh model.change cho 1 máy (Cách A). Trả command_id để theo dõi.</summary>
    Task<SendResult> SendModelChangeAsync(int channelId, string modelName, CancellationToken ct = default);
}
