using System.Globalization;
using System.Text.Json;
using OuterloopLabApi.Exceptions;
using OuterloopLabApi.Models;

namespace OuterloopLabApi.Services;

public sealed class CurrencyRateProvider : ICurrencyRateProvider
{
    private static readonly string[] RateContainerNames = ["rates", "conversion_rates"];
    private static readonly string[] ProviderDatePropertyNames = ["date", "effective_date"];
    private static readonly string[] ProviderSequencePropertyNames = ["timestamp", "time_last_update_unix", "sequence", "provider_sequence"];

    private readonly HttpClient _httpClient;
    private readonly ILogger<CurrencyRateProvider> _logger;

    public CurrencyRateProvider(HttpClient httpClient, ILogger<CurrencyRateProvider> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<NormalizedCurrencyRate> GetLatestRateAsync(string sourceCurrency, string targetCurrency, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(
                $"v1/latest?base={Uri.EscapeDataString(sourceCurrency)}&symbols={Uri.EscapeDataString(targetCurrency)}",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new RateProviderException(
                    "rate_provider_unavailable",
                    "A currency rate could not be retrieved from the configured provider.");
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);

            if (!TryNormalize(document.RootElement, sourceCurrency, targetCurrency, out var normalizedRate))
            {
                throw new RateProviderException(
                    "rate_provider_unavailable",
                    "A currency rate could not be normalized from the configured provider response.");
            }

            return normalizedRate;
        }
        catch (RateProviderException)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Currency provider HTTP request failed.");
            throw new RateProviderException(
                "rate_provider_unavailable",
                "A currency rate could not be retrieved from the configured provider.");
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "Currency provider payload parsing failed.");
            throw new RateProviderException(
                "rate_provider_unavailable",
                "A currency rate could not be normalized from the configured provider response.");
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Currency provider request timed out.");
            throw new RateProviderException(
                "rate_provider_unavailable",
                "A currency rate could not be retrieved from the configured provider.");
        }
    }

    public static bool TryNormalize(
        JsonElement root,
        string sourceCurrency,
        string targetCurrency,
        out NormalizedCurrencyRate normalizedRate)
    {
        if (!TryGetExchangeRate(root, targetCurrency, out var exchangeRate))
        {
            normalizedRate = default!;
            return false;
        }

        normalizedRate = new NormalizedCurrencyRate
        {
            SourceCurrency = sourceCurrency,
            TargetCurrency = targetCurrency,
            ExchangeRate = exchangeRate,
            ProviderDate = TryGetString(root, ProviderDatePropertyNames),
            ProviderSequenceMarker = TryGetString(root, ProviderSequencePropertyNames),
        };

        return true;
    }

    private static bool TryGetExchangeRate(JsonElement root, string targetCurrency, out decimal exchangeRate)
    {
        foreach (var containerName in RateContainerNames)
        {
            if (root.TryGetProperty(containerName, out var rateContainer)
                && rateContainer.ValueKind == JsonValueKind.Object
                && TryGetPropertyIgnoreCase(rateContainer, targetCurrency, out var rateElement)
                && TryGetDecimal(rateElement, out exchangeRate))
            {
                return true;
            }
        }

        if (root.TryGetProperty("info", out var info)
            && info.ValueKind == JsonValueKind.Object
            && TryGetPropertyIgnoreCase(info, "rate", out var infoRate)
            && TryGetDecimal(infoRate, out exchangeRate))
        {
            return true;
        }

        if (root.TryGetProperty("result", out var result)
            && TryGetDecimal(result, out exchangeRate))
        {
            return true;
        }

        exchangeRate = default;
        return false;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement root, string propertyName, out JsonElement value)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? TryGetString(JsonElement root, IEnumerable<string> propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (TryGetPropertyIgnoreCase(root, propertyName, out var element))
            {
                return element.ValueKind switch
                {
                    JsonValueKind.String => element.GetString(),
                    JsonValueKind.Number => element.GetRawText(),
                    _ => null,
                };
            }
        }

        return null;
    }

    private static bool TryGetDecimal(JsonElement element, out decimal value)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out value))
        {
            return true;
        }

        if (element.ValueKind == JsonValueKind.String
            && decimal.TryParse(element.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        value = default;
        return false;
    }
}
