namespace LineMonitor.Core.Services;

/// <summary>Kiểm tra & áp dụng auto-update (nếu đã cấu hình URL manifest).</summary>
public interface IUpdateService
{
    void CheckForUpdates();
}
