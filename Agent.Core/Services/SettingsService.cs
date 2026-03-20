using Agent.Core.Models;
using Agent.Core.Repositories;

namespace Agent.Core.Services;

public sealed class SettingsService(ISettingsRepository settingsRepository, IAgentSettingsValidator settingsValidator) : ISettingsService
{
    public AgentSettings Load()
    {
        var loaded = settingsRepository.Load();
        return settingsValidator.Normalize(loaded);
    }

    public void Save(AgentSettings settings)
    {
        var normalized = settingsValidator.Normalize(settings);
        settingsRepository.Save(normalized);
    }
}
