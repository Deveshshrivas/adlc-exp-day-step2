namespace OuterloopLabApi.Configuration;

public sealed class CurrencyApiOptions
{
    public const string BaseUrlKey = "CURRENCY_API_BASE_URL";
    public const string DefaultBaseUrl = "https://frankfurter.dev/";

    public string BaseUrl { get; set; } = DefaultBaseUrl;
}
