using Agent.Core.Models;

namespace Agent.Core.Services;

public interface IAssistantService
{
    Task<string> SendAsync(
        AgentSettings settings,
        string userMessage,
        AssistantRequestContext? requestContext = null,
        CancellationToken cancellationToken = default);
}
