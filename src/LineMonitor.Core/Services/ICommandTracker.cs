using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public interface ICommandTracker
{
    /// <summary>Gắn command_id với máy đã gửi.</summary>
    void Register(string commandId, int channelId);

    /// <summary>Trả channelId của command_id (null nếu không phải lệnh của app này).</summary>
    int? Resolve(string commandId);

    /// <summary>Map trạng thái báo cáo → trạng thái máy.</summary>
    MachineCommandState MapStatus(CommandReportDto report);
}
