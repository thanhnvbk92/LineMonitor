using System;
using System.Threading.Tasks;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public interface IProductionHubClient
{
    event Action<int, bool>? MachineOnlineChanged;      // channelId, online
    event Action<CommandReportDto>? CommandStatusReceived;
    event Action<bool>? ConnectionChanged;              // connected?

    Task StartAsync(int lineId);
    Task StopAsync();
}
