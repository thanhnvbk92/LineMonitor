using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;

namespace LineMonitor.Core.ViewModels;

public partial class SetupViewModel : ObservableObject
{
    private readonly ISetupStore _setup;

    [ObservableProperty] private string _apiBaseUrl = string.Empty;
    [ObservableProperty] private string _hubUrl = string.Empty;
    [ObservableProperty] private string _updateManifestUrl = string.Empty;
    [ObservableProperty] private LineDto? _selectedLine;
    [ObservableProperty] private string _message = string.Empty;

    public ObservableCollection<LineDto> Lines { get; } = new();
    public bool Saved { get; private set; }
    public event Action? RequestClose;

    public SetupViewModel(ISetupStore setup)
    {
        _setup = setup;
        var c = setup.Current;
        ApiBaseUrl = c.ApiBaseUrl;
        HubUrl = c.HubUrl;
        UpdateManifestUrl = c.UpdateManifestUrl;
    }

    [RelayCommand]
    private async Task LoadLinesAsync()
    {
        if (string.IsNullOrWhiteSpace(ApiBaseUrl))
        {
            Message = "Nhập địa chỉ API trước.";
            return;
        }
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri(ApiBaseUrl) };
            var api = new PmApiClient(http);
            var lines = await api.GetLinesAsync();
            Lines.Clear();
            foreach (var l in lines) Lines.Add(l);
            SelectedLine = Lines.FirstOrDefault(l => l.Id == _setup.Current.LineId) ?? Lines.FirstOrDefault();
            Message = $"Đã tải {Lines.Count} line.";
        }
        catch (Exception ex)
        {
            Message = "Lỗi tải line: " + ex.Message;
        }
    }

    [RelayCommand]
    private void Save()
    {
        if (SelectedLine is null)
        {
            Message = "Chưa chọn line.";
            return;
        }
        _setup.Save(new AppConfig(SelectedLine.Id, ApiBaseUrl, HubUrl, UpdateManifestUrl));
        Saved = true;
        Message = "Đã lưu cấu hình. (Nếu đang chạy, khởi động lại app để áp dụng.)";
        RequestClose?.Invoke();
    }
}
