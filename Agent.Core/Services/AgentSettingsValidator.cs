using Agent.Core.Data;
using Agent.Core.Models;

namespace Agent.Core.Services;

public sealed class AgentSettingsValidator : IAgentSettingsValidator
{
    public AgentSettings Normalize(AgentSettings? settings)
    {
        var source = settings ?? new AgentSettings();
        var normalizedEndpoint = string.IsNullOrWhiteSpace(source.Endpoint) ? Constants.DefaultEndpoint : source.Endpoint.Trim();
        var normalizedModel = string.IsNullOrWhiteSpace(source.Model) ? Constants.DefaultModel : source.Model.Trim();
        var normalizedPrompt = string.IsNullOrWhiteSpace(source.SystemPrompt) ? Constants.DefaultSystemPrompt : source.SystemPrompt.Trim();

        return new AgentSettings
        {
            ApiKey = string.IsNullOrWhiteSpace(source.ApiKey) ? null : source.ApiKey.Trim(),
            Model = normalizedModel,
            Endpoint = normalizedEndpoint,
            SystemPrompt = normalizedPrompt,
            AppearanceMode = NormalizeAppearanceMode(source.AppearanceMode)
        };
    }

    public string? ValidateForChat(AgentSettings settings, string userMessage)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            return Constants.ValidationMessageEmpty;
        }

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return Constants.ValidationApiKeyMissing;
        }

        if (!Uri.TryCreate(settings.Endpoint, UriKind.Absolute, out var endpointUri) ||
            (endpointUri.Scheme != Uri.UriSchemeHttp && endpointUri.Scheme != Uri.UriSchemeHttps))
        {
            return Constants.ValidationEndpointInvalid;
        }

        if (string.IsNullOrWhiteSpace(settings.Model))
        {
            return Constants.ValidationModelMissing;
        }

        return null;
    }

    private static string NormalizeAppearanceMode(string? appearanceMode)
    {
        var normalized = appearanceMode?.Trim().ToLowerInvariant();
        return normalized switch
        {
            Constants.AppearanceLight => Constants.AppearanceLight,
            Constants.AppearanceDark => Constants.AppearanceDark,
            _ => Constants.AppearanceSystem
        };
    }
}
