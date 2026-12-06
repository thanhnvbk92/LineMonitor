using System;
using System.IO;
using System.Text.Json;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

/// <summary>Đọc/ghi cấu hình JSON cạnh exe (hoặc đường dẫn chỉ định cho test).</summary>
public sealed class SetupStore : ISetupStore
{
    private static readonly JsonSerializerOptions Opts =
        new() { PropertyNameCaseInsensitive = true, WriteIndented = true };

    private readonly string _path;

    public AppConfig Current { get; private set; }

    public SetupStore(string? path = null)
    {
        _path = path ?? Path.Combine(AppContext.BaseDirectory, "config.json");
        Current = Load();
    }

    public bool IsLineConfigured => Current.LineId > 0;

    public void Save(AppConfig cfg)
    {
        Current = cfg;
        File.WriteAllText(_path, JsonSerializer.Serialize(cfg, Opts));
    }

    private AppConfig Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var json = File.ReadAllText(_path);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json, Opts);
                if (cfg != null) return cfg;
            }
        }
        catch { /* file hỏng → dùng mặc định */ }
        return new AppConfig();
    }
}
