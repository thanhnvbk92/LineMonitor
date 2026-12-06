using System;
using System.IO;
using System.Text;

namespace LineMonitor.Core.Services;

/// <summary>Ghi log ra file cạnh exe. Logging không bao giờ được ném lỗi.</summary>
public sealed class FileLoggerService : ILoggerService
{
    private readonly string _path;
    private readonly object _lock = new();

    public FileLoggerService(string? path = null)
        => _path = path ?? Path.Combine(AppContext.BaseDirectory, "logs", $"linemonitor-{DateTime.Now:yyyyMMdd}.log");

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message, Exception? ex = null) => Write("ERROR", ex is null ? message : $"{message} :: {ex}");

    private void Write(string level, string message)
    {
        try
        {
            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            lock (_lock)
                File.AppendAllText(_path, $"{DateTime.Now:HH:mm:ss} [{level}] {message}{Environment.NewLine}", Encoding.UTF8);
        }
        catch { /* nuốt lỗi logging */ }
    }
}
