using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;

namespace LineMonitor.Core.ViewModels;

/// <summary>
/// Màn hình "Mở khóa PID (RFMS)": nhập danh sách PID, kiểm tra lỗi NG (GET), mở khóa (PUT),
/// xuất CSV và xem log trực tiếp. Chuyển từ app TraceRFMS.
/// </summary>
public partial class RfmsViewModel : ObservableObject
{
    private readonly IRfmsApiService _api;
    private readonly ILoggerService _logger;
    private readonly IPidExportService _export;
    private readonly Action<Action> _dispatch;
    private readonly Func<string?>? _savePathPicker;

    [ObservableProperty] private string _pidInputText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    [ObservableProperty] private string _liveLogText = string.Empty;
    [ObservableProperty] private string _statusMessage = "Sẵn sàng";

    public ObservableCollection<PidResult> PidResults { get; } = new();

    /// <param name="dispatch">Hàm chạy action trên UI thread (vd Dispatcher.Invoke).</param>
    /// <param name="savePathPicker">Hàm mở hộp thoại lưu, trả về đường dẫn hoặc null nếu hủy.</param>
    public RfmsViewModel(
        IRfmsApiService api,
        ILoggerService logger,
        IPidExportService export,
        Action<Action> dispatch,
        Func<string?>? savePathPicker = null)
    {
        _api = api;
        _logger = logger;
        _export = export;
        _dispatch = dispatch;
        _savePathPicker = savePathPicker;
    }

    [RelayCommand]
    private Task CheckStatusAsync() => RunBatchAsync("kiểm tra trạng thái", p => _api.GetPidStatusAsync(p));

    [RelayCommand]
    private Task UnlockAsync() => RunBatchAsync("mở khóa", p => _api.UnlockPidAsync(p));

    private async Task RunBatchAsync(string action, Func<string, Task<PidResult>> call)
    {
        if (IsBusy) return;

        var pids = PidParser.Parse(PidInputText);
        if (pids.Count == 0)
        {
            StatusMessage = "Vui lòng nhập ít nhất một PID.";
            AppendLog($"[WARN] Danh sách PID trống khi {action}.");
            return;
        }

        IsBusy = true;
        _dispatch(() => PidResults.Clear());
        StatusMessage = $"Đang {action} {pids.Count} PID...";
        AppendLog($"[INFO] Bắt đầu {action} cho {pids.Count} PID.");

        try
        {
            var tasks = pids.Select(async pid =>
            {
                var result = await call(pid);
                _dispatch(() => PidResults.Add(result));
                AppendLog($"[{(result.IsSuccess ? "OK" : "NG")}] {pid}: {result.Message}");
            });
            await Task.WhenAll(tasks);
            StatusMessage = $"Hoàn thành {action} {pids.Count} PID.";
            AppendLog($"[INFO] Hoàn thành {action} cho {pids.Count} PID.");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Lỗi: {ex.Message}";
            _logger.Error($"Lỗi khi {action}: {ex.Message}", ex);
            AppendLog($"[ERR] {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        if (PidResults.Count == 0)
        {
            StatusMessage = "Không có dữ liệu để xuất.";
            return;
        }
        var path = _savePathPicker?.Invoke();
        if (string.IsNullOrWhiteSpace(path)) return;

        IsBusy = true;
        try
        {
            await _export.ExportToCsvAsync(PidResults.ToList(), path);
            StatusMessage = $"Xuất file thành công: {System.IO.Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Lỗi xuất CSV: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ClearInputs()
    {
        PidInputText = string.Empty;
        PidResults.Clear();
        StatusMessage = "Đã xóa dữ liệu nhập.";
        AppendLog("[INFO] Đã xóa dữ liệu đầu vào và kết quả.");
    }

    private void AppendLog(string line)
    {
        var stamped = $"{DateTime.Now:HH:mm:ss} {line}";
        _dispatch(() => LiveLogText += stamped + Environment.NewLine);
    }
}
