using Agent.Core.Shared.Interfaces;
using Agent.Core.Models;

namespace Agent.Core.Services;

public sealed class AssistantService(IAgentClient agentClient) : IAssistantService
{
    public Task<string> SendAsync(AgentSettings settings, string userMessage, CancellationToken cancellationToken = default)
    {
        return agentClient.SendAsync(settings, userMessage, cancellationToken);
    }
}
