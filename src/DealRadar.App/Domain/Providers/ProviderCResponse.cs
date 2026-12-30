namespace DealRadar.App.Domain.Providers;

public class ProviderCResponse
{
    public required ProviderCOffer[] Offers { get; init; }
}
public sealed class ProviderCOffer
{
    public required string Caption { get; init; }
    public required long PriceRubMinor { get; init; }
    public required bool InStock { get; init; }
    public required int DeliveryDays { get; init; }
    public required string Deeplink { get; init; }
}