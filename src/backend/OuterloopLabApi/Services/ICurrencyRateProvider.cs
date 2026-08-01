using OuterloopLabApi.Models;

namespace OuterloopLabApi.Services;

public interface ICurrencyRateProvider
{
    Task<NormalizedCurrencyRate> GetLatestRateAsync(string sourceCurrency, string targetCurrency, CancellationToken cancellationToken);
}
