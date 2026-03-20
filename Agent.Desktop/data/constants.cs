namespace Agent.Desktop.Data;

public static class Constants
{
    public const string RoleAssistant = "assistant";
    public const string RoleUser = "user";

    public const string StartupMessage = "Assistant is ready. Start a new chat or open settings to configure your assistant.";
    public const string ChatClearedMessage = "Chat cleared.";
    public const string NewChatTitle = "New chat";
    public const string DefaultLogoText = "AG";

    public const string StatusReady = "Ready";
    public const string StatusThinking = "Thinking...";
    public const string StatusRequestFailed = "Request failed";
    public const string StatusRegenerating = "Regenerating response...";
    public const string StatusResponseRegenerated = "Response regenerated.";
    public const string StatusRegenerateNoPrompt = "Cannot regenerate: no linked user prompt found.";
    public const string StatusRegenerateFailedPrefix = "Regenerate failed: ";
    public const string StatusResponseCopied = "Response copied to clipboard.";
    public const string StatusCopyFailedPrefix = "Copy failed: ";
    public const string StatusLoadChatsFailedPrefix = "Load chats failed: ";
    public const string StatusSettingsSaved = "Settings saved.";
    public const string StatusSettingsReloaded = "Settings reloaded";
    public const string StatusSaveFailedPrefix = "Save failed: ";
    public const string StatusReloadFailedPrefix = "Reload failed: ";
    public const string UiErrorPrefix = "Error: ";
    public const string SettingsSectionConnection = "Connection";
    public const string SettingsSectionModel = "Model";
    public const string SettingsSectionPrompt = "Prompt";
    public const string SettingsSectionAppearance = "Appearance";

    public const string ThemeOptionSystem = "System";
    public const string ThemeOptionLight = "Light";
    public const string ThemeOptionDark = "Dark";
    public const string ThemeLabel = "Theme";
    public const string LocalUserId = "desktop-local-user";

    public const int AgentClientTimeoutSeconds = 60;
    public const int ChatTitlePreviewLength = 28;
}
