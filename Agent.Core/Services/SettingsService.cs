using Agent.Core.Models;
using Agent.Core.Repositories;

namespace Agent.Core.Services;

public sealed class SettingsService(ISettingsRepository settingsRepository) : ISettingsService
{
    public AgentSettings Load()
    {
        return settingsRepository.Load();
    }

    public void Save(AgentSettings settings)
    {
        settingsRepository.Save(settings);
    }
}
