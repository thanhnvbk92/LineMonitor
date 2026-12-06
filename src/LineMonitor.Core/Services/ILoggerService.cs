using System;

namespace LineMonitor.Core.Services;

public interface ILoggerService
{
    void Info(string message);
    void Warn(string message);
    void Error(string message, Exception? ex = null);
}
