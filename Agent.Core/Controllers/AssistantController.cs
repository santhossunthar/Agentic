using Agent.Core.Models;
using Agent.Core.Services;

namespace Agent.Core.Controllers;

public sealed class AssistantController(
    ISettingsService settingsService,
    IAssistantService assistantService,
    IChatHistoryService chatHistoryService) : IAssistantController
{
    public AgentSettings LoadSettings()
    {
        return settingsService.Load();
    }

    public void SaveSettings(AgentSettings settings)
    {
        settingsService.Save(settings);
    }

    public Task<IReadOnlyList<ChatSessionRecord>> LoadChatSessionsAsync(string userId, CancellationToken cancellationToken = default)
    {
        return chatHistoryService.LoadByUserAsync(userId, cancellationToken);
    }

    public Task SaveChatSessionAsync(ChatSessionRecord session, CancellationToken cancellationToken = default)
    {
        return chatHistoryService.SaveAsync(session, cancellationToken);
    }

    public Task<string> SendMessageAsync(
        AgentSettings settings,
        string message,
        AssistantRequestContext? requestContext = null,
        CancellationToken cancellationToken = default)
    {
        return assistantService.SendAsync(settings, message, requestContext, cancellationToken);
    }
}
