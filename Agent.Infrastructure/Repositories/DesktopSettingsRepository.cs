using Agent.Core.Models;
using Agent.Infrastructure.Data;
using Agent.Infrastructure.Repositories.Interfaces;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Agent.Infrastructure.Repositories;

public sealed class DesktopSettingsRepository : IDesktopSettingsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private string UserSettingsPath
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Constants.SettingsFolderName,
            Constants.SettingsFileName);

    public AgentSettings Load()
    {
        if (!File.Exists(UserSettingsPath))
        {
            return new AgentSettings();
        }

        var json = File.ReadAllText(UserSettingsPath);
        var payload = JsonSerializer.Deserialize<SettingsPayload>(json);
        if (payload?.Agent is null)
        {
            return new AgentSettings();
        }

        if (!string.IsNullOrWhiteSpace(payload.Agent.ApiKey))
        {
            return payload.Agent;
        }

        if (!string.IsNullOrWhiteSpace(payload.EncryptedApiKey))
        {
            payload.Agent.ApiKey = DecryptApiKey(payload.EncryptedApiKey);
        }

        return payload.Agent;
    }

    public void Save(AgentSettings settings)
    {
        var folder = Path.GetDirectoryName(UserSettingsPath)!;
        Directory.CreateDirectory(folder);

        var settingsWithoutKey = new AgentSettings
        {
            ApiKey = null,
            Model = settings.Model,
            Endpoint = settings.Endpoint,
            SystemPrompt = settings.SystemPrompt,
            AppearanceMode = settings.AppearanceMode
        };

        var payload = new SettingsPayload
        {
            Version = Constants.SettingsSchemaVersion,
            EncryptedApiKey = EncryptApiKey(settings.ApiKey),
            Agent = settingsWithoutKey
        };

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        File.WriteAllText(UserSettingsPath, json);
    }

    private static string? EncryptApiKey(string? plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText))
        {
            return null;
        }

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var protectedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    private static string? DecryptApiKey(string encryptedBase64)
    {
        try
        {
            var protectedBytes = Convert.FromBase64String(encryptedBase64);
            var plainBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (CryptographicException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private sealed class SettingsPayload
    {
        public string Version { get; set; } = Constants.SettingsSchemaVersion;
        public string? EncryptedApiKey { get; set; }
        public AgentSettings Agent { get; set; } = new();
    }
}
