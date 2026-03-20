using Agent.Core.Data;
using Agent.Core.Shared.Interfaces;
using Agent.Core.Models;
using System.Net.Http;

namespace Agent.Core.Services;

public sealed class AssistantService(
    IAgentClient agentClient,
    IAgentSettingsValidator settingsValidator,
    IAzureSocWorkflowService azureSocWorkflowService,
    IConversationMemoryService conversationMemoryService) : IAssistantService
{
    public async Task<string> SendAsync(
        AgentSettings settings,
        string userMessage,
        AssistantRequestContext? requestContext = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = settingsValidator.Normalize(settings);
        var context = requestContext ?? AssistantRequestContext.Default;

        if (azureSocWorkflowService.IsSocCommand(userMessage))
        {
            var socResponse = await azureSocWorkflowService.ExecuteAsync(userMessage, cancellationToken);
            conversationMemoryService.RecordTurn(context, userMessage, socResponse);
            return socResponse;
        }

        var agenticSocResponse = await azureSocWorkflowService.TryExecuteAgenticAsync(normalized, userMessage, cancellationToken);
        if (!string.IsNullOrWhiteSpace(agenticSocResponse))
        {
            conversationMemoryService.RecordTurn(context, userMessage, agenticSocResponse);
            return agenticSocResponse;
        }

        var validationError = settingsValidator.ValidateForChat(normalized, userMessage);
        if (validationError is not null)
        {
            return validationError;
        }

        try
        {
            var memoryAwarePrompt = conversationMemoryService.BuildPromptWithMemory(context, userMessage.Trim());
            var response = await agentClient.SendAsync(normalized, memoryAwarePrompt, cancellationToken);
            conversationMemoryService.RecordTurn(context, userMessage, response);
            return response;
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
