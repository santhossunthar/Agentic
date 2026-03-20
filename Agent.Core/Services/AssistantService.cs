using Agent.Core.Data;
using Agent.Core.Shared.Interfaces;
using Agent.Core.Models;
using System.Net.Http;

namespace Agent.Core.Services;

public sealed class AssistantService(IAgentClient agentClient, IAgentSettingsValidator settingsValidator) : IAssistantService
{
    public async Task<string> SendAsync(AgentSettings settings, string userMessage, CancellationToken cancellationToken = default)
    {
        var normalized = settingsValidator.Normalize(settings);
        var validationError = settingsValidator.ValidateForChat(normalized, userMessage);
        if (validationError is not null)
        {
            return validationError;
        }

        try
        {
            return await agentClient.SendAsync(normalized, userMessage.Trim(), cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Constants.ErrorTimeout;
        }
        catch (HttpRequestException ex)
        {
            return $"{Constants.ErrorNetworkPrefix}{ex.Message}";
        }
    }
}
