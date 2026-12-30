namespace DealRadar.App.Domain.Providers;

public sealed class ProviderAResponse
{
    public required string Title { get; init; }
    public required long Price { get; init; }
    public required string Currency { get; init; }
    public required int DeliveryDays { get; init; }
    public required bool InStock { get; init; }
    public required string Link { get; init; }
}