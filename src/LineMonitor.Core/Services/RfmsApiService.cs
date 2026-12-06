using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

/// <summary>
/// Dịch vụ RFMS TraceBackHistory: GET kiểm tra lỗi NG theo PID, PUT mở khóa PID.
/// HttpClient được cấu hình BaseAddress = URL gốc RFMS (vd http://10.221.191.183:8081/).
/// </summary>
public sealed class RfmsApiService : IRfmsApiService
{
    private const string GetErrorLogPath = "api/TraceBackHistory/getErorrLogByPid/";
    private const string UnlockPath = "api/TraceBackHistory/unlockPID/";

    private readonly HttpClient _http;
    private readonly ILoggerService _logger;

    public RfmsApiService(HttpClient http, ILoggerService logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<PidResult> GetPidStatusAsync(string pid, CancellationToken ct = default)
    {
        var result = new PidResult { Pid = pid, Method = "GET", Timestamp = DateTime.Now };
        _logger.Info($"RFMS GET kiểm tra lỗi cho PID: {pid}");

        try
        {
            using var response = await _http.GetAsync($"{GetErrorLogPath}{Uri.EscapeDataString(pid)}", ct);
            result.StatusCode = $"{(int)response.StatusCode} {response.StatusCode}";

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                ParseErrorLog(result, body);
            }
            else
            {
                result.IsSuccess = false;
                result.Message = await response.Content.ReadAsStringAsync(ct);
                _logger.Warn($"RFMS GET PID {pid} thất bại: {result.StatusCode} - {result.Message}");
            }
        }
        catch (Exception ex)
        {
            result.IsSuccess = false;
            result.StatusCode = "Exception";
            result.Message = ex.Message;
            _logger.Error($"Lỗi RFMS GET cho PID {pid}: {ex.Message}", ex);
        }

        return result;
    }

    public async Task<PidResult> UnlockPidAsync(string pid, CancellationToken ct = default)
    {
        var result = new PidResult { Pid = pid, Method = "PUT", Timestamp = DateTime.Now };
        _logger.Info($"RFMS PUT mở khóa PID: {pid}");

        try
        {
            using var content = new StringContent(string.Empty);
            using var response = await _http.PutAsync($"{UnlockPath}{Uri.EscapeDataString(pid)}", content, ct);
            result.IsSuccess = response.IsSuccessStatusCode;
            result.StatusCode = $"{(int)response.StatusCode} {response.StatusCode}";
            result.Message = await response.Content.ReadAsStringAsync(ct);

            if (result.IsSuccess)
                _logger.Info($"RFMS PUT PID {pid} thành công: {result.StatusCode} - {result.Message}");
            else
                _logger.Warn($"RFMS PUT PID {pid} thất bại: {result.StatusCode} - {result.Message}");
        }
        catch (Exception ex)
        {
            result.IsSuccess = false;
            result.StatusCode = "Exception";
            result.Message = ex.Message;
            _logger.Error($"Lỗi RFMS PUT cho PID {pid}: {ex.Message}", ex);
        }

        return result;
    }

    /// <summary>
    /// Phân tích phản hồi GET: mảng rỗng = Normal (không lỗi NG); mảng có phần tử = đang bị block,
    /// tóm tắt từng lỗi (station, valuE_NG, creatE_TIME).
    /// </summary>
    private void ParseErrorLog(PidResult result, string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                result.IsSuccess = false;
                result.Message = $"Phản hồi không hợp lệ: {body}";
                _logger.Warn($"RFMS GET PID {result.Pid} không phải mảng: {body}");
                return;
            }

            int count = doc.RootElement.GetArrayLength();
            if (count == 0)
            {
                result.IsSuccess = true;
                result.Message = "Normal (Không có lỗi NG)";
                _logger.Info($"PID {result.Pid} trạng thái Normal.");
                return;
            }

            result.IsSuccess = false; // có lỗi NG = đang bị block
            var summaries = new List<string>();
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                string station = el.TryGetProperty("station", out var s) ? s.GetString() ?? "" : "";
                string valueNg = el.TryGetProperty("valuE_NG", out var v) ? v.GetString() ?? "" : "";
                string createTime = el.TryGetProperty("creatE_TIME", out var t) ? t.GetString() ?? "" : "";
                summaries.Add($"{station} ({valueNg}) lúc {createTime}");
            }

            result.Message = $"NG ({count} lỗi): " + string.Join("; ", summaries);
            _logger.Warn($"PID {result.Pid} phát hiện {count} lỗi NG: {result.Message}");
        }
        catch (JsonException)
        {
            result.IsSuccess = false;
            result.Message = $"Phản hồi không hợp lệ: {body}";
            _logger.Warn($"RFMS GET PID {result.Pid} không phải JSON hợp lệ: {body}");
        }
    }
}
