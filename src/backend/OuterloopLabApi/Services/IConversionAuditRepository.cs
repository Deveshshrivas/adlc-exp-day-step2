using OuterloopLabApi.Models;

namespace OuterloopLabApi.Services;

public interface IConversionAuditRepository
{
    Task SaveAsync(ConversionAuditRecord record, CancellationToken cancellationToken);

    Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<ConversionAuditRecord>> GetRecentAsync(int limit, CancellationToken cancellationToken);
}
