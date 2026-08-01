namespace OuterloopLabApi.Models;

public sealed class NormalizedCurrencyRate
{
    public string SourceCurrency { get; init; } = string.Empty;

    public string TargetCurrency { get; init; } = string.Empty;

    public decimal ExchangeRate { get; init; }

    public string? ProviderDate { get; init; }

    public string? ProviderSequenceMarker { get; init; }
}
