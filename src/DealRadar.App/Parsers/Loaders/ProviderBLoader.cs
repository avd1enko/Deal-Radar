using System.Text.Json;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;

namespace DealRadar.App.Parsers.Loaders;

public static class ProviderBLoader
{
    public static IReadOnlyList<OfferModel> LoadB(string productJson, string provider, string product)
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var response = JsonSerializer.Deserialize<ProviderBResponse>(productJson, options) ?? throw new JsonException("Empty provider-B response");

        var offers = new List<OfferModel>();
        var items = response.Items ?? throw new JsonException("Missing provider B items");

        foreach (var item in items)
        {
            if (item is null || item.Cost is null || item.Shipping is null)
            {
                throw new JsonException("Invalid provider B item");
            }

            if (item.Cost.Amount < 0 || string.IsNullOrWhiteSpace(item.Cost.CurrencyCode))
            {
                throw new JsonException("Invalid price or currency");
            }

            var offer = new OfferModel
            {
                ProductId = product,
                ProviderId = provider,
                Title = item.Name,
                Price = new Money { AmountMinor = item.Cost.Amount, Currency = item.Cost.CurrencyCode },
                Url = item.Url,
                Available = item.Available,
                DeliveryDays = item.Shipping.Days
            };
            offers.Add(offer);
        }
        return offers;
    }
}