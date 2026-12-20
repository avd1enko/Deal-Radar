using DealRadar.App.Domain.Offer;

namespace DealRadar.App.Domain;

public sealed record PriceAlert(string Type, string ProductId, string ProviderId, Money Price);
public static class PriceAlertRules
{
    public static PriceAlert? CheckTargetPrice(ProductConfig product, string providerId, Money price)
    {
        if (price.AmountMinor > product.TargetPriceMinor)
        {
            return null;
        }

        return new PriceAlert("target_price_reached", product.Id, providerId, price);
    }

    public static PriceAlert? CheckPriceDrop(
        string productId, string providerId, Money price, long? previousPrice)
    {
        if (previousPrice is long oldPrice && price.AmountMinor < oldPrice)
        {
            return new PriceAlert("price_drop", productId, providerId, price);
        }

        return null;
    }
}