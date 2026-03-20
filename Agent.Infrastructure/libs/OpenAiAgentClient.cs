using Agent.Core.Models;
using Agent.Infrastructure.Data;
using Agent.Infrastructure.Libs.Interfaces;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Agent.Infrastructure.Libs;

public sealed class OpenAiAgentClient(HttpClient httpClient) : IOpenAiAgentClient
{
    public async Task<string> SendAsync(AgentSettings settings, string userMessage, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return Constants.ErrorApiKeyMissing;
        }

        using var request = BuildRequest(settings, userMessage);
        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return string.Format(Constants.ErrorRequestFailedFormat, (int)response.StatusCode, payload);
        }

        try
        {
            return ExtractResponseText(payload);
        }
        catch (JsonException)
        {
            return Constants.ErrorInvalidJsonResponse;
        }
    }

    private HttpRequestMessage BuildRequest(AgentSettings settings, string userMessage)
    {
        var body = new
        {
            model = settings.Model,
            input = new object[]
            {
                new
                {
                    role = Constants.RoleSystem,
                    content = new[]
                    {
                        new { type = Constants.InputTypeText, text = settings.SystemPrompt }
                    }
                },
                new
                {
                    role = Constants.RoleUser,
                    content = new[]
                    {
                        new { type = Constants.InputTypeText, text = userMessage }
                    }
                }
            }
        };

        var request = new HttpRequestMessage(HttpMethod.Post, settings.Endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, Constants.ContentTypeJson)
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(Constants.ContentTypeJson));
        return request;
    }

    private static string ExtractResponseText(string payload)
    {
        using var doc = JsonDocument.Parse(payload);

        if (doc.RootElement.TryGetProperty("output_text", out var outputText) && outputText.ValueKind == JsonValueKind.String)
        {
            return outputText.GetString() ?? string.Empty;
        }

        if (doc.RootElement.TryGetProperty("output", out var output) && output.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in output.EnumerateArray())
            {
                if (!item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var contentItem in content.EnumerateArray())
                {
                    if (contentItem.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                    {
                        return text.GetString() ?? string.Empty;
                    }
                }
            }
        }

        return Constants.ErrorNoTextResponse;
    }
}
