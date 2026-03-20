namespace Agent.Infrastructure.Data;

public static class Constants
{
    public const string SettingsSchemaVersion = "2";
    public const string SettingsFolderName = "AgentMvp";
    public const string SettingsFileName = "settings.json";
    public const string DatabaseFileName = "agent.db";
    public const string SchemaScriptRelativePath = "migrations\\db.sql";
    public const string DpapiEntropy = "AgentMvp:OpenAI:ApiKey:v1";
    public const string AuditFolderName = "audit";
    public const string SocAuditFileName = "soc-security-audit.log";

    public const string ContentTypeJson = "application/json";
    public const string RoleSystem = "system";
    public const string RoleUser = "user";
    public const string InputTypeText = "input_text";

    public const string ErrorApiKeyMissing = "OpenAI API key is not configured. Add it in the desktop UI settings and save.";
    public const string ErrorInvalidJsonResponse = "The model response payload was not valid JSON.";
    public const string ErrorNoTextResponse = "No text response was returned by the model.";
    public const string ErrorRequestFailedFormat = "Request failed ({0}): {1}";
}
