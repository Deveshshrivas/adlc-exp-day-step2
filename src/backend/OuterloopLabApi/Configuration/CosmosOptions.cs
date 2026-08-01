using System.ComponentModel.DataAnnotations;

namespace OuterloopLabApi.Configuration;

public sealed class CosmosOptions
{
    [Required]
    [Url]
    public string Uri { get; set; } = string.Empty;

    [Required]
    public string DatabaseName { get; set; } = string.Empty;

    [Required]
    public string ContainerName { get; set; } = string.Empty;

    [Required]
    public string AccountName { get; set; } = string.Empty;

    [Required]
    public string ResourceGroupName { get; set; } = string.Empty;

    [Required]
    public string Region { get; set; } = string.Empty;

    [Required]
    public string ManagedIdentityClientId { get; set; } = string.Empty;
}
