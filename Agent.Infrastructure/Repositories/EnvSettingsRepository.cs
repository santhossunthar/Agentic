using Agent.Core.Models;
using Agent.Infrastructure.Repositories.Interfaces;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Agent.Infrastructure.Repositories;

public sealed class DesktopSettingsRepository : IDesktopSettingsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private const string CurrentSchemaVersion = "2";
    private string UserSettingsPath
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AgentMvp", "settings.json");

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

        // Backward compatibility: if plaintext key exists from previous versions, keep it.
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

        var keyToEncrypt = settings.ApiKey;
        var settingsWithoutKey = new AgentSettings
        {
            ApiKey = null,
            Model = settings.Model,
            Endpoint = settings.Endpoint,
            SystemPrompt = settings.SystemPrompt
        };

        var payload = new SettingsPayload
        {
            Version = CurrentSchemaVersion,
            EncryptedApiKey = EncryptApiKey(keyToEncrypt),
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
        public string Version { get; set; } = CurrentSchemaVersion;
        public string? EncryptedApiKey { get; set; }
        public AgentSettings Agent { get; set; } = new();
    }
}
