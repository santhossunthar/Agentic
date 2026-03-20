using Agent.Core.Models;

namespace Agent.Core.Services;

public interface IAzureSocWorkflowService
{
    bool IsSocCommand(string userMessage);
    Task<string> ExecuteAsync(string userMessage, CancellationToken cancellationToken = default);
    Task<string?> TryExecuteAgenticAsync(AgentSettings settings, string userMessage, CancellationToken cancellationToken = default);
}
