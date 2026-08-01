namespace OuterloopLabApi.Services;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
