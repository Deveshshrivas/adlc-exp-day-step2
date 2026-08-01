using System.ComponentModel.DataAnnotations;

namespace OuterloopLabApi.Models;

public sealed class ConvertCurrencyRequest
{
    [Range(typeof(decimal), "0.0001", "79228162514264337593543950335")]
    public decimal Amount { get; set; }

    [Required]
    [RegularExpression("^[A-Za-z]{3}$")]
    public string SourceCurrency { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^[A-Za-z]{3}$")]
    public string TargetCurrency { get; set; } = string.Empty;
}
