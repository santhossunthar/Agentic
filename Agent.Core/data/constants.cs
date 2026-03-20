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

    public const string SocHelpNote1 = "- Azure CLI must be installed and authenticated (`az login`).";
    public const string SocHelpNote2 = "- This MVP allows read-only SOC helper operations only.";
    public const string SocGuardrailBlockedMessage = "Response blocked by SOC guardrails because sensitive material was detected.";
    public const string SocGuardrailPolicyLabel = "SOC Guardrail Policy";
    public const string SocRuleStructuredFieldFilter = "structured_field_filter";
    public const string SocRuleLineClamp = "line_clamp";
    public const string SocRuleCharClamp = "char_clamp";
    public const string SocRuleSensitiveRedaction = "sensitive_redaction";
    public const string SocRuleEmailTokenization = "email_tokenization";
    public const string SocRuleIpTokenization = "ip_tokenization";
    public const string SocRedactedToken = "[REDACTED]";
    public const int SocMaxPromptChars = 2000;
    public const int SocMaxCommandOutputChars = 12000;
    public const int SocMaxLines = 220;
    public const int SocMaxJsonDepth = 6;
    public const int SocMaxJsonArrayItems = 80;
    public const int SocMemoryMaxChars = 5000;
    public const int SocMemoryTtlMinutes = 15;

    public const int MemoryMaxSessionTurns = 24;
    public const int MemoryShortTermTurnPairs = 4;
    public const int MemoryMaxIntentProfiles = 80;
    public const int MemoryProfileHintsLimit = 2;
    public const int MemoryIntentKeyTokenLimit = 6;
    public const int MemoryPromptLineChars = 220;
    public const double MemorySimilarityThreshold = 0.22;
}
