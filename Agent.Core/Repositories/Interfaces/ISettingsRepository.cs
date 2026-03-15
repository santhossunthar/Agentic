using Agent.Core.Models;

namespace Agent.Core.Repositories;

public interface ISettingsRepository
{
    AgentSettings Load();
    void Save(AgentSettings settings);
}
