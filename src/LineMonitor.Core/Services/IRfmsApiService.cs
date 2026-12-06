using System.Threading;
using System.Threading.Tasks;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

/// <summary>Gọi RFMS TraceBackHistory: kiểm tra lỗi NG (GET) và mở khóa PID (PUT).</summary>
public interface IRfmsApiService
{
    Task<PidResult> GetPidStatusAsync(string pid, CancellationToken ct = default);
    Task<PidResult> UnlockPidAsync(string pid, CancellationToken ct = default);
}
