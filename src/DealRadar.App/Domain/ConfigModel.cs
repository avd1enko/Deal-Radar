namespace DealRadar.App.Domain;

public sealed class ConfigModel
{
    public required string Currency { get; init; }
    public required int TimeoutMs { get; init; }
    public required int RetryCount { get; init; }
    public required ProviderConfig[] Providers { get; init; }
    public required ProductConfig[] Products { get; init; }
    public Uri? FxUrl { get; init; }
}
public record ProviderConfig(string Id, string Url);
public record ProductConfig(string Id, long TargetPriceMinor);
