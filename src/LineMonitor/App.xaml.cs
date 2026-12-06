using System;
using System.Net.Http;
using System.Windows;
using LineMonitor.Core.Services;
using LineMonitor.Core.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace LineMonitor;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = default!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var sc = new ServiceCollection();
        ConfigureServices(sc);
        Services = sc.BuildServiceProvider();

        var logger = Services.GetRequiredService<ILoggerService>();
        logger.Info("LineMonitor khởi động.");

        var setup = Services.GetRequiredService<ISetupStore>();
        if (!setup.IsLineConfigured)
        {
            new SetupWindow().ShowDialog();
        }

        if (!setup.IsLineConfigured)
        {
            MessageBox.Show("Chưa cấu hình line — thoát ứng dụng.", "Line Monitor",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown();
            return;
        }

        new MainWindow().Show();
    }

    private static void ConfigureServices(IServiceCollection sc)
    {
        sc.AddSingleton<ISetupStore>(_ => new SetupStore());
        sc.AddSingleton<ILoggerService>(_ => new FileLoggerService());
        sc.AddSingleton<ILineTreeBuilder, LineTreeBuilder>();
        sc.AddSingleton<ICommandTracker, CommandTracker>();

        sc.AddSingleton<IPmApiClient>(sp =>
        {
            var cfg = sp.GetRequiredService<ISetupStore>().Current;
            var http = new HttpClient();
            if (!string.IsNullOrWhiteSpace(cfg.ApiBaseUrl))
                http.BaseAddress = new Uri(cfg.ApiBaseUrl);
            return new PmApiClient(http);
        });

        sc.AddSingleton<IProductionHubClient>(sp =>
        {
            var cfg = sp.GetRequiredService<ISetupStore>().Current;
            return new ProductionHubClient(cfg.HubUrl, sp.GetRequiredService<ILoggerService>());
        });

        sc.AddSingleton(sp => new MainViewModel(
            sp.GetRequiredService<ISetupStore>(),
            sp.GetRequiredService<IPmApiClient>(),
            sp.GetRequiredService<IProductionHubClient>(),
            sp.GetRequiredService<ICommandTracker>(),
            sp.GetRequiredService<ILineTreeBuilder>(),
            sp.GetRequiredService<ILoggerService>(),
            a => Application.Current.Dispatcher.Invoke(a)));

        sc.AddTransient(sp => new SetupViewModel(sp.GetRequiredService<ISetupStore>()));

        // RFMS: tra cứu & mở khóa PID (TraceBackHistory). URL lấy từ config, mặc định server RFMS cũ.
        sc.AddSingleton<IRfmsApiService>(sp =>
        {
            var cfg = sp.GetRequiredService<ISetupStore>().Current;
            var baseUrl = string.IsNullOrWhiteSpace(cfg.RfmsBaseUrl)
                ? "http://10.221.191.183:8081/"
                : cfg.RfmsBaseUrl;
            if (!baseUrl.EndsWith('/')) baseUrl += "/";
            var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(60) };
            return new RfmsApiService(http, sp.GetRequiredService<ILoggerService>());
        });
        sc.AddSingleton<IPidExportService>(sp => new PidExportService(sp.GetRequiredService<ILoggerService>()));

        sc.AddSingleton(sp => new RfmsViewModel(
            sp.GetRequiredService<IRfmsApiService>(),
            sp.GetRequiredService<ILoggerService>(),
            sp.GetRequiredService<IPidExportService>(),
            a => Application.Current.Dispatcher.Invoke(a),
            PickCsvSavePath));

        sc.AddSingleton<IUpdateService>(sp => new UpdateService(
            sp.GetRequiredService<ISetupStore>(), sp.GetRequiredService<ILoggerService>()));
    }

    /// <summary>Hộp thoại chọn nơi lưu CSV (WPF), trả về đường dẫn hoặc null nếu hủy.</summary>
    private static string? PickCsvSavePath()
    {
        var sfd = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            FileName = $"TraceResult_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };
        return sfd.ShowDialog() == true ? sfd.FileName : null;
    }
}
