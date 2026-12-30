namespace DealRadar.App.Domain.Offer;

public class OfferModel
{
    public required string ProductId { get; init; }
    public required string ProviderId { get; init; }
    public required string Title { get; init; }
    public required Money Price { get; init; }
    public required string Url { get; init; }
    public required bool Available { get; init; }
    public required int DeliveryDays { get; init; }
}