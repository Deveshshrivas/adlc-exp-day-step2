using Microsoft.Azure.Cosmos;
using OuterloopLabApi.Models;

namespace OuterloopLabApi.Services;

public sealed class CosmosConversionAuditRepository : IConversionAuditRepository
{
    private readonly Container _container;

    public CosmosConversionAuditRepository(Container container)
    {
        _container = container;
    }

    public async Task SaveAsync(ConversionAuditRecord record, CancellationToken cancellationToken)
    {
        await _container.UpsertItemAsync(
            record,
            new PartitionKey(record.PartitionKey),
            cancellationToken: cancellationToken);
    }

    public async Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _container.ReadItemAsync<ConversionAuditRecord>(
                auditId,
                new PartitionKey(ConversionAuditRecord.PartitionKeyValue),
                cancellationToken: cancellationToken);

            return response.Resource;
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyCollection<ConversionAuditRecord>> GetRecentAsync(int limit, CancellationToken cancellationToken)
    {
        var query = new QueryDefinition(
            "SELECT * FROM c WHERE c.partitionKey = @partitionKey ORDER BY c.executedAtUtc DESC")
            .WithParameter("@partitionKey", ConversionAuditRecord.PartitionKeyValue);

        var iterator = _container.GetItemQueryIterator<ConversionAuditRecord>(
            query,
            requestOptions: new QueryRequestOptions
            {
                PartitionKey = new PartitionKey(ConversionAuditRecord.PartitionKeyValue),
            });

        var items = new List<ConversionAuditRecord>(limit);

        while (iterator.HasMoreResults && items.Count < limit)
        {
            var page = await iterator.ReadNextAsync(cancellationToken);

            foreach (var item in page)
            {
                items.Add(item);

                if (items.Count == limit)
                {
                    break;
                }
            }
        }

        return items;
    }
}
