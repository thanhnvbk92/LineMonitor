using System;
using System.Collections.Generic;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Xunit;

namespace LineMonitor.Tests;

public class PidParserAndExportTests
{
    private sealed class NullLogger : ILoggerService
    {
        public void Info(string message) { }
        public void Warn(string message) { }
        public void Error(string message, Exception? ex = null) { }
    }

    [Fact]
    public void Parse_SplitsOnManySeparators_AndDedupes()
    {
        var list = PidParser.Parse("A1, A2; A3\nA4 A5\r\nA1");
        Assert.Equal(new[] { "A1", "A2", "A3", "A4", "A5" }, list);
    }

    [Fact]
    public void Parse_EmptyOrWhitespace_ReturnsEmpty()
    {
        Assert.Empty(PidParser.Parse(null));
        Assert.Empty(PidParser.Parse("   \r\n  "));
    }

    [Fact]
    public void BuildCsv_HasHeaderAndEscapesCommas()
    {
        var svc = new PidExportService(new NullLogger());
        var rows = new List<PidResult>
        {
            new() { Pid = "P1", Method = "GET", IsSuccess = true, StatusCode = "200 OK", Message = "Normal", Timestamp = new DateTime(2026, 1, 2, 3, 4, 5) },
            new() { Pid = "P2", Method = "GET", IsSuccess = false, StatusCode = "200 OK", Message = "NG (2 lỗi): a; b, c", Timestamp = new DateTime(2026, 1, 2, 3, 4, 6) },
        };

        var csv = svc.BuildCsv(rows);

        Assert.Contains("PID,Method,IsSuccess,StatusCode,Message,Timestamp", csv);
        Assert.Contains("P1,GET,TRUE,200 OK,Normal,2026-01-02 03:04:05", csv);
        // Message chứa dấu phẩy -> phải được bọc nháy kép
        Assert.Contains("\"NG (2 lỗi): a; b, c\"", csv);
    }
}
