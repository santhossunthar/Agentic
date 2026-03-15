using Agent.Core.Models;
using Agent.Infrastructure.libs.Interfaces;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Agent.Infrastructure.libs;

public sealed class OpenAiAgentClient(HttpClient httpClient) : IOpenAiAgentClient
{
    public async Task<string> SendAsync(AgentSettings settings, string userMessage, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return "OpenAI API key is not configured. Add it in the desktop UI settings and save.";
        }

        using var request = BuildRequest(settings, userMessage);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return $"Request failed ({(int)response.StatusCode}): {payload}";
        }

        return ExtractResponseText(payload);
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
                    role = "system",
                    content = new[]
                    {
                        new { type = "input_text", text = settings.SystemPrompt }
                    }
                },
                new
                {
                    role = "user",
                    content = new[]
                    {
                        new { type = "input_text", text = userMessage }
                    }
                }
            }
        };

        var request = new HttpRequestMessage(HttpMethod.Post, settings.Endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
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

        return "No text response was returned by the model.";
    }
}
