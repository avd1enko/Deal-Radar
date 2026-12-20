namespace DealRadar.App.Domain.Offer;

public readonly struct Money
{
    public required long AmountMinor { get; init; }
    public required string Currency { get; init; }

    public override string ToString()
    {
        return $"{AmountMinor / 100m:F2} {Currency}";
    }
}