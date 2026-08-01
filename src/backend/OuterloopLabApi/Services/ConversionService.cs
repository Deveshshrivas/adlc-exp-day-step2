using OuterloopLabApi.Models;

namespace OuterloopLabApi.Services;

public sealed class ConversionService : IConversionService
{
    private readonly ICurrencyRateProvider _currencyRateProvider;
    private readonly IConversionAuditRepository _conversionAuditRepository;
    private readonly IClock _clock;

    public ConversionService(
        ICurrencyRateProvider currencyRateProvider,
        IConversionAuditRepository conversionAuditRepository,
        IClock clock)
    {
        _currencyRateProvider = currencyRateProvider;
        _conversionAuditRepository = conversionAuditRepository;
        _clock = clock;
    }

    public async Task<ConversionAuditRecord> ConvertAsync(ConvertCurrencyRequest request, CancellationToken cancellationToken)
    {
        var normalizedSourceCurrency = NormalizeCurrency(request.SourceCurrency);
        var normalizedTargetCurrency = NormalizeCurrency(request.TargetCurrency);

        NormalizedCurrencyRate normalizedRate;

        if (normalizedSourceCurrency == normalizedTargetCurrency)
        {
            normalizedRate = new NormalizedCurrencyRate
            {
                SourceCurrency = normalizedSourceCurrency,
                TargetCurrency = normalizedTargetCurrency,
                ExchangeRate = 1m,
                ProviderSequenceMarker = "identity-rate",
            };
        }
        else
        {
            normalizedRate = await _currencyRateProvider.GetLatestRateAsync(
                normalizedSourceCurrency,
                normalizedTargetCurrency,
                cancellationToken);
        }

        var record = new ConversionAuditRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            PartitionKey = ConversionAuditRecord.PartitionKeyValue,
            Amount = decimal.Round(request.Amount, 4, MidpointRounding.AwayFromZero),
            SourceCurrency = normalizedSourceCurrency,
            TargetCurrency = normalizedTargetCurrency,
            ExchangeRate = decimal.Round(normalizedRate.ExchangeRate, 6, MidpointRounding.AwayFromZero),
            ConvertedAmount = decimal.Round(request.Amount * normalizedRate.ExchangeRate, 4, MidpointRounding.AwayFromZero),
            ProviderDate = normalizedRate.ProviderDate,
            ProviderSequenceMarker = normalizedRate.ProviderSequenceMarker,
            ExecutedAtUtc = _clock.UtcNow,
        };

        await _conversionAuditRepository.SaveAsync(record, cancellationToken);
        return record;
    }

    public Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken)
        => _conversionAuditRepository.GetByIdAsync(auditId, cancellationToken);

    public Task<IReadOnlyCollection<ConversionAuditRecord>> GetRecentAsync(int limit, CancellationToken cancellationToken)
        => _conversionAuditRepository.GetRecentAsync(limit, cancellationToken);

    private static string NormalizeCurrency(string value) => value.Trim().ToUpperInvariant();
}
