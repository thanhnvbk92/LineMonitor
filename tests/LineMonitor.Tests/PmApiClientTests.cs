using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using LineMonitor.Core.Services;
using Xunit;

namespace LineMonitor.Tests;

public class PmApiClientTests
{
    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _code;
        private readonly string _resp;
        public string? LastBody;
        public string? LastUrl;

        public FakeHandler(HttpStatusCode code, string resp) { _code = code; _resp = resp; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            LastUrl = request.RequestUri?.ToString();
            if (request.Content != null) LastBody = await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(_code) { Content = new StringContent(_resp) };
        }
    }

    private static PmApiClient Make(FakeHandler h)
        => new PmApiClient(new HttpClient(h) { BaseAddress = new Uri("http://localhost/") });

    [Fact]
    public async Task SendModelChange_ParsesCommandId()
    {
        var h = new FakeHandler(HttpStatusCode.OK, "{\"status\":\"success\",\"command_id\":\"ab12\"}");
        var r = await Make(h).SendModelChangeAsync(100, "ABC-1");

        Assert.True(r.Ok);
        Assert.Equal("ab12", r.CommandId);
        Assert.Contains("\"command\":\"model.change\"", h.LastBody);
        Assert.Contains("\"model_name\":\"ABC-1\"", h.LastBody);
        Assert.Contains("\"channelId\":100", h.LastBody);
    }

    [Fact]
    public async Task SendModelChange_Conflict_ReturnsError()
    {
        var h = new FakeHandler(HttpStatusCode.Conflict, "{\"error\":\"no client connected\"}");
        var r = await Make(h).SendModelChangeAsync(100, "ABC-1");

        Assert.False(r.Ok);
        Assert.NotNull(r.Error);
    }
}
