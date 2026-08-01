using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Azure.Core;
using Azure.ResourceManager;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Options;
using OuterloopLabApi.Configuration;

namespace OuterloopLabApi.Services;

public sealed class CosmosStartupInitializer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly CosmosClient _cosmosClient;
    private readonly TokenCredential _tokenCredential;
    private readonly CosmosOptions _cosmosOptions;
    private readonly ILogger<CosmosStartupInitializer> _logger;

    public CosmosStartupInitializer(
        CosmosClient cosmosClient,
        TokenCredential tokenCredential,
        IOptions<CosmosOptions> cosmosOptions,
        ILogger<CosmosStartupInitializer> logger)
    {
        _cosmosClient = cosmosClient;
        _tokenCredential = tokenCredential;
        _cosmosOptions = cosmosOptions.Value;
        _logger = logger;
    }

    public async Task EnsureReadyAsync(CancellationToken cancellationToken = default)
    {
        await TryProvisionViaArmAsync(cancellationToken);

        try
        {
            var database = await _cosmosClient.CreateDatabaseIfNotExistsAsync(
                _cosmosOptions.DatabaseName,
                cancellationToken: cancellationToken);

            await database.Database.CreateContainerIfNotExistsAsync(
                new ContainerProperties(_cosmosOptions.ContainerName, "/partitionKey"),
                cancellationToken: cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Token-authenticated Cosmos DB data-plane initialization failed.");
            throw;
        }
    }

    private async Task TryProvisionViaArmAsync(CancellationToken cancellationToken)
    {
        try
        {
            var subscriptionId = await TryResolveSubscriptionIdAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(subscriptionId))
            {
                _logger.LogWarning("Skipping ARM provisioning because no subscription could be resolved for the managed identity.");
                return;
            }

            var accessToken = await _tokenCredential.GetTokenAsync(
                new TokenRequestContext(["https://management.azure.com/.default"]),
                cancellationToken);

            using var httpClient = new HttpClient
            {
                BaseAddress = new Uri("https://management.azure.com/"),
                Timeout = TimeSpan.FromSeconds(20),
            };

            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Token);

            await PutArmResourceAsync(
                httpClient,
                $"subscriptions/{subscriptionId}/resourceGroups/{_cosmosOptions.ResourceGroupName}/providers/Microsoft.DocumentDB/databaseAccounts/{_cosmosOptions.AccountName}/sqlDatabases/{_cosmosOptions.DatabaseName}?api-version=2024-05-15",
                new
                {
                    location = _cosmosOptions.Region,
                    properties = new
                    {
                        resource = new
                        {
                            id = _cosmosOptions.DatabaseName,
                        },
                        options = new { },
                    },
                },
                cancellationToken);

            await PutArmResourceAsync(
                httpClient,
                $"subscriptions/{subscriptionId}/resourceGroups/{_cosmosOptions.ResourceGroupName}/providers/Microsoft.DocumentDB/databaseAccounts/{_cosmosOptions.AccountName}/sqlDatabases/{_cosmosOptions.DatabaseName}/containers/{_cosmosOptions.ContainerName}?api-version=2024-05-15",
                new
                {
                    location = _cosmosOptions.Region,
                    properties = new
                    {
                        resource = new
                        {
                            id = _cosmosOptions.ContainerName,
                            partitionKey = new
                            {
                                paths = new[] { "/partitionKey" },
                                kind = "Hash",
                            },
                        },
                        options = new { },
                    },
                },
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "ARM-based Cosmos DB provisioning failed; continuing to token-authenticated data-plane initialization.");
        }
    }

    private async Task<string?> TryResolveSubscriptionIdAsync(CancellationToken cancellationToken)
    {
        var armClient = new ArmClient(_tokenCredential);

        await foreach (var subscription in armClient.GetSubscriptions().GetAllAsync(cancellationToken))
        {
            return subscription.Data.SubscriptionId;
        }

        return null;
    }

    private async Task PutArmResourceAsync(HttpClient httpClient, string relativeUrl, object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await httpClient.PutAsync(relativeUrl, content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"ARM provisioning call failed with status {(int)response.StatusCode}: {responseBody}");
        }
    }
}
