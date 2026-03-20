using Agent.Core.Models;

namespace Agent.Core.Shared.Interfaces;

public interface IAuditTrailWriter
{
    Task WriteAsync(SecurityAuditRecord record, CancellationToken cancellationToken = default);
}
