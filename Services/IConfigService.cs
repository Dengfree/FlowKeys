using FlowKeys.Models;

namespace FlowKeys.Services;

public interface IConfigService
{
    AppConfig Load();
    void Save(AppConfig config);
}
