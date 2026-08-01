using System.Text.Json;
using OuterloopLabApi.Services;

namespace Tests;

public sealed class CurrencyRateProviderTests
{
    [Fact]
    public void TryNormalize_SupportsRatesPayload()
    {
        using var document = JsonDocument.Parse("""
        {
          "date": "2026-08-01",
          "rates": {
            "EUR": 0.92
          }
        }
        """);

        var success = CurrencyRateProvider.TryNormalize(document.RootElement, "USD", "EUR", out var result);

        Assert.True(success);
        Assert.Equal(0.92m, result.ExchangeRate);
        Assert.Equal("2026-08-01", result.ProviderDate);
    }

    [Fact]
    public void TryNormalize_SupportsConversionRatesPayload()
    {
        using var document = JsonDocument.Parse("""
        {
          "timestamp": 1722522225,
          "conversion_rates": {
            "EUR": "0.92"
          }
        }
        """);

        var success = CurrencyRateProvider.TryNormalize(document.RootElement, "USD", "EUR", out var result);

        Assert.True(success);
        Assert.Equal(0.92m, result.ExchangeRate);
        Assert.Equal("1722522225", result.ProviderSequenceMarker);
    }
}
