using System.Collections.Generic;
using System.Linq;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

/// <summary>Lọc model theo nhóm model của các trạm trong line đã chọn.</summary>
public static class ModelFilter
{
    public static IReadOnlyList<ModelDto> ForLine(
        IReadOnlyList<ModelDto> models, IReadOnlyList<StationDto> stations, int lineId)
    {
        var groups = stations
            .Where(s => s.LineId == lineId && s.ModelGroupId.HasValue)
            .Select(s => s.ModelGroupId!.Value)
            .ToHashSet();

        if (groups.Count == 0) return models; // line không có nhóm → hiện tất cả

        var filtered = models.Where(m => m.ModelGroupId.HasValue && groups.Contains(m.ModelGroupId.Value)).ToList();
        return filtered.Count > 0 ? filtered : models; // tránh combo rỗng
    }
}
