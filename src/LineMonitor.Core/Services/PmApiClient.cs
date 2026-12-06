using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public sealed class PmApiClient : IPmApiClient
{
    private static readonly JsonSerializerOptions ReadOpts = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _http;

    public PmApiClient(HttpClient http) => _http = http;

    public Task<IReadOnlyList<LineDto>> GetLinesAsync(CancellationToken ct = default)
        => GetListAsync<LineDto>("api/v1/master/lines", ct);

    public Task<IReadOnlyList<StationDto>> GetStationsAsync(CancellationToken ct = default)
        => GetListAsync<StationDto>("api/v1/master/stations", ct);

    public Task<IReadOnlyList<ChannelDto>> GetChannelsAsync(CancellationToken ct = default)
        => GetListAsync<ChannelDto>("api/v1/master/channels", ct);

    public Task<IReadOnlyList<ModelDto>> GetModelsAsync(CancellationToken ct = default)
        => GetListAsync<ModelDto>("api/v1/master/models", ct);

    public async Task<SendResult> SendModelChangeAsync(int channelId, string modelName, CancellationToken ct = default)
    {
        try
        {
            var payload = new SendPayload("model.change", new ModelChangeData(modelName), channelId);
            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var resp = await _http.PostAsync("api/v1/commands/send", content, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new SendResult(false, null, $"HTTP {(int)resp.StatusCode}: {body}");
            var parsed = JsonSerializer.Deserialize<SendResponse>(body, ReadOpts);
            return new SendResult(true, parsed?.CommandId, null);
        }
        catch (Exception ex)
        {
            return new SendResult(false, null, ex.Message);
        }
    }

    private async Task<IReadOnlyList<T>> GetListAsync<T>(string url, CancellationToken ct)
    {
        var body = await _http.GetStringAsync(url, ct);
        return JsonSerializer.Deserialize<List<T>>(body, ReadOpts) ?? new List<T>();
    }

    private sealed record SendPayload(
        [property: JsonPropertyName("command")] string Command,
        [property: JsonPropertyName("data")] object Data,
        [property: JsonPropertyName("channelId")] int ChannelId);

    private sealed record ModelChangeData(
        [property: JsonPropertyName("model_name")] string ModelName);

    private sealed record SendResponse(
        [property: JsonPropertyName("command_id")] string? CommandId,
        [property: JsonPropertyName("status")] string? Status);
}
