using Azure.Core;
using Azure.Identity;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Options;
using OuterloopLabApi.Configuration;
using OuterloopLabApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.Sources.Clear();
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddProblemDetails();
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services
    .AddOptions<CosmosOptions>()
    .Configure(options =>
    {
        options.Uri = builder.Configuration["COSMOS_DB_URI"] ?? string.Empty;
        options.DatabaseName = builder.Configuration["COSMOS_DB_DATABASE"] ?? string.Empty;
        options.ContainerName = builder.Configuration["COSMOS_DB_CONTAINER"] ?? string.Empty;
        options.AccountName = builder.Configuration["COSMOS_DB_ACCOUNT_NAME"] ?? string.Empty;
        options.ResourceGroupName = builder.Configuration["COSMOS_DB_RESOURCE_GROUP"] ?? string.Empty;
        options.Region = builder.Configuration["COSMOS_DB_REGION"] ?? string.Empty;
        options.ManagedIdentityClientId = builder.Configuration["AZURE_MANAGED_IDENTITY_CLIENT_ID"] ?? string.Empty;
    })
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<CurrencyApiOptions>()
    .Configure(options =>
    {
        options.BaseUrl = builder.Configuration[CurrencyApiOptions.BaseUrlKey] ?? CurrencyApiOptions.DefaultBaseUrl;
    });

builder.Services.AddSingleton<TokenCredential>(serviceProvider =>
{
    var cosmosOptions = serviceProvider.GetRequiredService<IOptions<CosmosOptions>>().Value;

    return new DefaultAzureCredential(new DefaultAzureCredentialOptions
    {
        ManagedIdentityClientId = cosmosOptions.ManagedIdentityClientId,
    });
});

builder.Services.AddSingleton(serviceProvider =>
{
    var cosmosOptions = serviceProvider.GetRequiredService<IOptions<CosmosOptions>>().Value;
    var credential = serviceProvider.GetRequiredService<TokenCredential>();

    return new CosmosClient(
        cosmosOptions.Uri,
        credential,
        new CosmosClientOptions
        {
            SerializerOptions = new CosmosSerializationOptions
            {
                PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase,
            },
        });
});

builder.Services.AddSingleton(serviceProvider =>
{
    var cosmosOptions = serviceProvider.GetRequiredService<IOptions<CosmosOptions>>().Value;
    var cosmosClient = serviceProvider.GetRequiredService<CosmosClient>();

    return cosmosClient.GetContainer(cosmosOptions.DatabaseName, cosmosOptions.ContainerName);
});

builder.Services.AddHttpClient<ICurrencyRateProvider, CurrencyRateProvider>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<CurrencyApiOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IConversionAuditRepository, CosmosConversionAuditRepository>();
builder.Services.AddScoped<IConversionService, ConversionService>();
builder.Services.AddSingleton<CosmosStartupInitializer>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<CosmosStartupInitializer>();
    await initializer.EnsureReadyAsync();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
