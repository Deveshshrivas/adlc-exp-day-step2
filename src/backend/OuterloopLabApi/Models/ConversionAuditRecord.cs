using System.Text.Json.Serialization;

namespace OuterloopLabApi.Models;

public sealed class ConversionAuditRecord
{
    public const string PartitionKeyValue = "conversion-audit";

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    public string PartitionKey { get; set; } = PartitionKeyValue;

    public string SourceCurrency { get; set; } = string.Empty;

    public string TargetCurrency { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public decimal ExchangeRate { get; set; }

    public decimal ConvertedAmount { get; set; }

    public string? ProviderDate { get; set; }

    public string? ProviderSequenceMarker { get; set; }

    public DateTimeOffset ExecutedAtUtc { get; set; }
}
