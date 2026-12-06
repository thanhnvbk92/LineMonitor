using System.Collections.Generic;
using System.Threading.Tasks;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

/// <summary>Xuất kết quả PID ra file CSV (UTF-8 BOM).</summary>
public interface IPidExportService
{
    Task ExportToCsvAsync(IEnumerable<PidResult> results, string filePath);
    /// <summary>Tạo nội dung CSV (dùng chung cho xuất file và test).</summary>
    string BuildCsv(IEnumerable<PidResult> results);
}
