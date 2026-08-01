using OuterloopLabApi.Models;

namespace OuterloopLabApi.Services;

public interface IConversionService
{
    Task<ConversionAuditRecord> ConvertAsync(ConvertCurrencyRequest request, CancellationToken cancellationToken);

    Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<ConversionAuditRecord>> GetRecentAsync(int limit, CancellationToken cancellationToken);
}
