namespace Agent.Core.Data;

public static class Constants
{
    public const string DefaultModel = "gpt-4.1-mini";
    public const string DefaultEndpoint = "https://api.openai.com/v1/responses";
    public const string DefaultSystemPrompt = "You are a practical desktop assistant that gives concise, actionable responses.";

    public const string ValidationMessageEmpty = "Message cannot be empty.";
    public const string ValidationApiKeyMissing = "OpenAI API key is not configured. Add it in the desktop UI settings and save.";
    public const string ValidationEndpointInvalid = "Endpoint must be a valid absolute HTTP/HTTPS URL.";
    public const string ValidationModelMissing = "Model must be configured.";

    public const string ErrorTimeout = "Request timed out. Check connectivity and try again.";
    public const string ErrorNetworkPrefix = "Network error: ";

    public const string AppearanceSystem = "system";
    public const string AppearanceLight = "light";
    public const string AppearanceDark = "dark";
}
