using System.Text.Json;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;

namespace DealRadar.App.Parsers.Loaders;

public class ProviderALoader
{
    public static OfferModel LoadA(string productJson, string provider, string product)
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        var response = JsonSerializer.Deserialize<ProviderAResponse>(productJson, options) ?? throw new JsonException("Empty provider-A response");

        if (response.Price < 0 || string.IsNullOrWhiteSpace(response.Currency))
        {
            throw new JsonException("Invalid price or currency");
        }
        var offer = new OfferModel
        {
            ProductId = product,
            ProviderId = provider,
            Title = response.Title,
            Price = new Money { AmountMinor = response.Price, Currency = response.Currency },
            Url = response.Link,
            Available = response.InStock,
            DeliveryDays = response.DeliveryDays
        };
        return offer;
    }
}