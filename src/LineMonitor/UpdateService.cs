using System;
using AutoUpdaterDotNET;
using LineMonitor.Core.Services;

namespace LineMonitor;

/// <summary>Auto-update qua AutoUpdater.NET, URL manifest lấy từ cấu hình (trống = bỏ qua).</summary>
public sealed class UpdateService : IUpdateService
{
    private readonly ISetupStore _setup;
    private readonly ILoggerService _logger;

    public UpdateService(ISetupStore setup, ILoggerService logger)
    {
        _setup = setup;
        _logger = logger;
    }

    public void CheckForUpdates()
    {
        var url = _setup.Current.UpdateManifestUrl;
        if (string.IsNullOrWhiteSpace(url))
        {
            _logger.Info("Auto-update: chưa cấu hình URL manifest, bỏ qua.");
            return;
        }
        try
        {
            AutoUpdater.Start(url);
            _logger.Info($"Auto-update: đã kiểm tra {url}.");
        }
        catch (Exception ex)
        {
            _logger.Error("Auto-update lỗi", ex);
        }
    }
}
