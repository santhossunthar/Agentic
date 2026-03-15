using Agent.Core.Models;

namespace Agent.Core.Services;

public interface ISettingsService
{
    AgentSettings Load();
    void Save(AgentSettings settings);
}
