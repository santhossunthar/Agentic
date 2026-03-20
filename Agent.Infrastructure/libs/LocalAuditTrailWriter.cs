using Agent.Core.Models;
using Agent.Core.Shared.Interfaces;
using Agent.Infrastructure.Data;
using System.Text.Json;

namespace Agent.Infrastructure.Libs;

public sealed class LocalAuditTrailWriter : IAuditTrailWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private string AuditFilePath
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Constants.SettingsFolderName,
            Constants.AuditFolderName,
            Constants.SocAuditFileName);

    public async Task WriteAsync(SecurityAuditRecord record, CancellationToken cancellationToken = default)
    {
        try
        {
            var directory = Path.GetDirectoryName(AuditFilePath)!;
            Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(record, JsonOptions);
            await File.AppendAllTextAsync(AuditFilePath, json + Environment.NewLine, cancellationToken);
        }
        catch
        {
            // Guardrail auditing must never break user workflows.
        }
    }
}
