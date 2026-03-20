using Agent.Core.Data;

namespace Agent.Core.Models;

public sealed class AgentSettings
{
    public string? ApiKey { get; set; }
    public string Model { get; set; } = Constants.DefaultModel;
    public string Endpoint { get; set; } = Constants.DefaultEndpoint;
    public string SystemPrompt { get; set; } = Constants.DefaultSystemPrompt;
    public string AppearanceMode { get; set; } = Constants.AppearanceSystem;
}
