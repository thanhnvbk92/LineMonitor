using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public interface ISetupStore
{
    AppConfig Current { get; }
    bool IsLineConfigured { get; }
    void Save(AppConfig cfg);
}
