namespace DealRadar.App.Domain.Offer;

public readonly struct Money
{
    public required long AmountMinor { get; init; }
    public required string Currency { get; init; }
}