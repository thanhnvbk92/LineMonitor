using System;

namespace LineMonitor.Core.Models;

/// <summary>Kết quả tra cứu/mở khóa một PID trên RFMS (TraceBackHistory).</summary>
public sealed class PidResult
{
    public string Pid { get; set; } = string.Empty;
    /// <summary>"GET" (kiểm tra lỗi NG) hoặc "PUT" (mở khóa).</summary>
    public string Method { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string StatusCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;

    public string FormattedTime => Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
}
