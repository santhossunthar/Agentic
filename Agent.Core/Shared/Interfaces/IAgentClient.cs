using Agent.Core.Models;

namespace Agent.Core.Shared.Interfaces;

public interface IAgentClient
{
    Task<string> SendAsync(AgentSettings settings, string userMessage, CancellationToken cancellationToken = default);
}
