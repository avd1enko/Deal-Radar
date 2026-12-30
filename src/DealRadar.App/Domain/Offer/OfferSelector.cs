namespace DealRadar.App.Domain.Offer;

public class OfferSelector
{
    public static OfferModel? FindBest(IEnumerable<OfferModel> offers, string currency)
    {
        return offers
            .Where(offer => offer.Available && offer.Price.Currency == currency)
            .OrderBy(offer => offer.Price.AmountMinor)
            .ThenBy(offer => offer.DeliveryDays)
            .ThenBy(offer => offer.ProviderId, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}