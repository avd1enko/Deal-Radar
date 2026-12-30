using System.Text.Json;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;

namespace DealRadar.App.Parsers.Loaders;

public static class ProviderCLoader
{
    public static IReadOnlyList<OfferModel> LoadC(string productJson, string provider, string product)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        var items = JsonSerializer.Deserialize<ProviderCResponse>(productJson, options)?.Offers
                    ?? throw new JsonException("Missing provider C offers");

        var offers = new List<OfferModel>();

        foreach (var item in items)
        {
            if (item is null || item.PriceRubMinor < 0)
            {
                throw new JsonException("Invalid provider C offer");
            }

            offers.Add(new OfferModel
            {
                ProductId = product,
                ProviderId = provider,
                Title = item.Caption,
                Price = new Money { AmountMinor = item.PriceRubMinor, Currency = "RUB" },
                Url = item.Deeplink,
                Available = item.InStock,
                DeliveryDays = item.DeliveryDays
            });
        }

        return offers;
    }
}