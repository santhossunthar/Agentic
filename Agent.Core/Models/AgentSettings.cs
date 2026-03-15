namespace Agent.Core.Models;

public sealed class AgentSettings
{
    public string? ApiKey { get; set; }
    public string Model { get; set; } = "gpt-4.1-mini";
    public string Endpoint { get; set; } = "https://api.openai.com/v1/responses";
    public string SystemPrompt { get; set; } = "You are a practical desktop assistant that gives concise, actionable responses.";
}
