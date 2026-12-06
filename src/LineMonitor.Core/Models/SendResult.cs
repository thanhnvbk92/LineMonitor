namespace LineMonitor.Core.Models;

/// <summary>Kết quả gửi 1 lệnh change-model cho 1 máy.</summary>
public record SendResult(bool Ok, string? CommandId, string? Error);
