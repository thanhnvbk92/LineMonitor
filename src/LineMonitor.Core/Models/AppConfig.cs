namespace LineMonitor.Core.Models;

/// <summary>Cấu hình app: 1 line cố định + địa chỉ server.</summary>
public record AppConfig(int LineId, string ApiBaseUrl, string HubUrl)
{
    public AppConfig() : this(0, string.Empty, string.Empty) { }
}
