namespace LineMonitor.Core.Models;

/// <summary>Báo cáo trạng thái 1 lệnh từ ProductionHub.ReceiveCommandStatus.</summary>
public record CommandReportDto(string CommandId, string Status, int Progress, string? Error, bool Skipped);
