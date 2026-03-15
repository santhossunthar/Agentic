using Agent.Core.Models;

namespace Agent.Core.Controllers;

public interface IAssistantController
{
    AgentSettings LoadSettings();
    void SaveSettings(AgentSettings settings);
    Task<string> SendMessageAsync(AgentSettings settings, string message, CancellationToken cancellationToken = default);
}
