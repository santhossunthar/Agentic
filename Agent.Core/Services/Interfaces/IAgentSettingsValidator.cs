using Agent.Core.Models;

namespace Agent.Core.Services;

public interface IAgentSettingsValidator
{
    AgentSettings Normalize(AgentSettings? settings);
    string? ValidateForChat(AgentSettings settings, string userMessage);
}
