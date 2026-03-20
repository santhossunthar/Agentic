using Agent.Core.Models;

namespace Agent.Core.Controllers;

public interface IAssistantController
{
    AgentSettings LoadSettings();
    void SaveSettings(AgentSettings settings);
    Task<IReadOnlyList<ChatSessionRecord>> LoadChatSessionsAsync(string userId, CancellationToken cancellationToken = default);
    Task SaveChatSessionAsync(ChatSessionRecord session, CancellationToken cancellationToken = default);
    Task<string> SendMessageAsync(
        AgentSettings settings,
        string message,
        AssistantRequestContext? requestContext = null,
        CancellationToken cancellationToken = default);
}
