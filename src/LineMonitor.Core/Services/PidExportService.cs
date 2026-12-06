using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public sealed class PidExportService : IPidExportService
{
    private readonly ILoggerService _logger;

    public PidExportService(ILoggerService logger) => _logger = logger;

    public string BuildCsv(IEnumerable<PidResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine("PID,Method,IsSuccess,StatusCode,Message,Timestamp");
        foreach (var r in results)
        {
            sb.AppendLine(string.Join(",",
                Escape(r.Pid),
                Escape(r.Method),
                r.IsSuccess ? "TRUE" : "FALSE",
                Escape(r.StatusCode),
                Escape(r.Message),
                Escape(r.FormattedTime)));
        }
        return sb.ToString();
    }

    public async Task ExportToCsvAsync(IEnumerable<PidResult> results, string filePath)
    {
        _logger.Info($"Xuất CSV: {filePath}");
        try
        {
            var bytes = Encoding.UTF8.GetBytes(BuildCsv(results));
            var bom = Encoding.UTF8.GetPreamble();
            using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
            await fs.WriteAsync(bom, 0, bom.Length);
            await fs.WriteAsync(bytes, 0, bytes.Length);
            _logger.Info($"Xuất CSV thành công: {filePath}");
        }
        catch (Exception ex)
        {
            _logger.Error($"Lỗi xuất CSV: {ex.Message}", ex);
            throw;
        }
    }

    private static string Escape(string? field)
    {
        if (string.IsNullOrEmpty(field)) return string.Empty;
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
            return $"\"{field.Replace("\"", "\"\"")}\"";
        return field;
    }
}
