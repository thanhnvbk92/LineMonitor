using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using LineMonitor.Core.Services;
using Xunit;

namespace LineMonitor.Tests;

public class RfmsApiServiceTests
{
    private sealed class NullLogger : ILoggerService
    {
        public void Info(string message) { }
        public void Warn(string message) { }
        public void Error(string message, Exception? ex = null) { }
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _code;
        private readonly string _resp;
        public string? LastUrl;
        public HttpMethod? LastMethod;

        public FakeHandler(HttpStatusCode code, string resp) { _code = code; _resp = resp; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            LastUrl = request.RequestUri?.ToString();
            LastMethod = request.Method;
            return Task.FromResult(new HttpResponseMessage(_code) { Content = new StringContent(_resp) });
        }
    }

    private static RfmsApiService Make(FakeHandler h)
        => new(new HttpClient(h) { BaseAddress = new Uri("http://rfms.local/") }, new NullLogger());

    [Fact]
    public async Task Get_EmptyArray_IsNormalSuccess()
    {
        var h = new FakeHandler(HttpStatusCode.OK, "[]");
        var r = await Make(h).GetPidStatusAsync("PID123");

        Assert.True(r.IsSuccess);
        Assert.Contains("Normal", r.Message);
        Assert.Equal("GET", r.Method);
        Assert.Equal("PID123", r.Pid);
        Assert.Contains("getErorrLogByPid/PID123", h.LastUrl);
    }

    [Fact]
    public async Task Get_NonEmptyArray_IsNgBlocked()
    {
        var json = "[{\"model\":\"M1\",\"station\":\"ST5\",\"valuE_NG\":\"VOLT\",\"creatE_TIME\":\"2026-01-01 10:00\"}]";
        var h = new FakeHandler(HttpStatusCode.OK, json);
        var r = await Make(h).GetPidStatusAsync("PID9");

        Assert.False(r.IsSuccess);
        Assert.Contains("NG (1 lỗi)", r.Message);
        Assert.Contains("ST5", r.Message);
        Assert.Contains("VOLT", r.Message);
    }

    [Fact]
    public async Task Get_NonArrayBody_IsFailure()
    {
        var h = new FakeHandler(HttpStatusCode.OK, "{\"message\":\"oops\"}");
        var r = await Make(h).GetPidStatusAsync("PID9");

        Assert.False(r.IsSuccess);
        Assert.Contains("không hợp lệ", r.Message);
    }

    [Fact]
    public async Task Get_HttpError_IsFailure()
    {
        var h = new FakeHandler(HttpStatusCode.InternalServerError, "server down");
        var r = await Make(h).GetPidStatusAsync("PID9");

        Assert.False(r.IsSuccess);
        Assert.Contains("500", r.StatusCode);
    }

    [Fact]
    public async Task Unlock_Success()
    {
        var h = new FakeHandler(HttpStatusCode.OK, "unlocked");
        var r = await Make(h).UnlockPidAsync("PID7");

        Assert.True(r.IsSuccess);
        Assert.Equal("PUT", r.Method);
        Assert.Equal(HttpMethod.Put, h.LastMethod);
        Assert.Contains("unlockPID/PID7", h.LastUrl);
    }

    [Fact]
    public async Task Unlock_Failure()
    {
        var h = new FakeHandler(HttpStatusCode.BadRequest, "nope");
        var r = await Make(h).UnlockPidAsync("PID7");

        Assert.False(r.IsSuccess);
        Assert.Contains("400", r.StatusCode);
    }
}
