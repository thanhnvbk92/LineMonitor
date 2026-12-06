using System;
using System.Collections.Generic;
using System.Linq;

namespace LineMonitor.Core.Services;

/// <summary>Tách danh sách PID từ chuỗi nhập (xuống dòng, phẩy, chấm phẩy, khoảng trắng), bỏ trùng.</summary>
public static class PidParser
{
    public static List<string> Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return new List<string>();

        return input
            .Split(new[] { '\r', '\n', ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim())
            .Where(p => p.Length > 0)
            .Distinct()
            .ToList();
    }
}
