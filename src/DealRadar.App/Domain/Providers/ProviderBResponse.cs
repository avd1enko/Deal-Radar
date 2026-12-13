namespace DealRadar.App.Domain.Providers;

public class ProviderBResponse
{
    public required ProviderBItem[] Items { get; init; }
}
public sealed class ProviderBItem
{
    public required string Name { get; init; }
    public required ProviderBCost Cost { get; init; }
    public required ProviderBShipping Shipping { get; init; }
    public required bool Available { get; init; }
    public required string Url { get; init; }
}

public record ProviderBCost { 
    public required long Amount { get; init; } 
    public required string CurrencyCode { get; init; } 
}
public record ProviderBShipping { public required int Days { get; init; } }