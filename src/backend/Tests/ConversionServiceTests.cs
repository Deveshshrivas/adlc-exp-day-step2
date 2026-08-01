using OuterloopLabApi.Exceptions;
using OuterloopLabApi.Models;
using OuterloopLabApi.Services;

namespace Tests;

public sealed class ConversionServiceTests
{
    [Fact]
    public async Task ConvertAsync_NormalizesCurrencies_ComputesValues_AndPersistsAuditRecord()
    {
        var rateProvider = new FakeRateProvider(new NormalizedCurrencyRate
        {
            SourceCurrency = "USD",
            TargetCurrency = "EUR",
            ExchangeRate = 0.92m,
            ProviderDate = "2026-08-01",
            ProviderSequenceMarker = "123456789",
        });
        var repository = new InMemoryRepository();
        var clock = new FakeClock(new DateTimeOffset(2026, 8, 1, 14, 23, 45, 123, TimeSpan.Zero));
        var service = new ConversionService(rateProvider, repository, clock);

        var result = await service.ConvertAsync(new ConvertCurrencyRequest
        {
            Amount = 100m,
            SourceCurrency = "usd",
            TargetCurrency = "eur",
        }, CancellationToken.None);

        Assert.Equal("USD", result.SourceCurrency);
        Assert.Equal("EUR", result.TargetCurrency);
        Assert.Equal(0.92m, result.ExchangeRate);
        Assert.Equal(92m, result.ConvertedAmount);
        Assert.Equal("2026-08-01", result.ProviderDate);
        Assert.Equal("123456789", result.ProviderSequenceMarker);
        Assert.Equal(clock.UtcNow, result.ExecutedAtUtc);
        Assert.Single(repository.Records);
    }

    [Fact]
    public async Task ConvertAsync_DoesNotPersist_WhenRateProviderFails()
    {
        var repository = new InMemoryRepository();
        var service = new ConversionService(
            new FailingRateProvider(),
            repository,
            new FakeClock(DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<RateProviderException>(() => service.ConvertAsync(new ConvertCurrencyRequest
        {
            Amount = 50m,
            SourceCurrency = "USD",
            TargetCurrency = "EUR",
        }, CancellationToken.None));

        Assert.Empty(repository.Records);
    }

    private sealed class FakeRateProvider : ICurrencyRateProvider
    {
        private readonly NormalizedCurrencyRate _rate;

        public FakeRateProvider(NormalizedCurrencyRate rate)
        {
            _rate = rate;
        }

        public Task<NormalizedCurrencyRate> GetLatestRateAsync(string sourceCurrency, string targetCurrency, CancellationToken cancellationToken)
            => Task.FromResult(_rate);
    }

    private sealed class FailingRateProvider : ICurrencyRateProvider
    {
        public Task<NormalizedCurrencyRate> GetLatestRateAsync(string sourceCurrency, string targetCurrency, CancellationToken cancellationToken)
            => throw new RateProviderException("rate_provider_unavailable", "Provider unavailable");
    }

    private sealed class InMemoryRepository : IConversionAuditRepository
    {
        public List<ConversionAuditRecord> Records { get; } = [];

        public Task SaveAsync(ConversionAuditRecord record, CancellationToken cancellationToken)
        {
            Records.Add(record);
            return Task.CompletedTask;
        }

        public Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken)
            => Task.FromResult(Records.FirstOrDefault(record => record.Id == auditId));

        public Task<IReadOnlyCollection<ConversionAuditRecord>> GetRecentAsync(int limit, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyCollection<ConversionAuditRecord>>(Records.Take(limit).ToArray());
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }
}
