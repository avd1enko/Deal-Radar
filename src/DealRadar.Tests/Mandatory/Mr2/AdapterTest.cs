using System.Text.Json;
using DealRadar.App.Parsers.Loaders;

namespace DealRadar.Tests.Mandatory.Mr2;

/// <summary>
/// Юнит-тесты MR2: адаптеры, превращающие три разных формата партнёров
/// в единый доменный <c>Offer</c>.
/// </summary>
public class AdapterTest
{
    [Fact(DisplayName = "Формат провайдера A превращается в Offer")]
    public void AdapterAProducesOffer()
    {
        const string json =
            """
            {
                "title": "Наушники X (a)",
                "price": 749000,
                "currency": "RUB",
                "deliveryDays": 2,
                "inStock": true,
                "link": "https://partner-a.example/headphones-x"
            }
            """;

        var offer = ProviderALoader.LoadA(json, "provider-a", "headphones-x");

        Assert.Equal("headphones-x", offer.ProductId);
        Assert.Equal("provider-a", offer.ProviderId);
        Assert.Equal("Наушники X (a)", offer.Title);
        Assert.Equal(749_000L, offer.Price.AmountMinor);
        Assert.Equal("RUB", offer.Price.Currency);
        Assert.Equal(2, offer.DeliveryDays);
        Assert.True(offer.Available);
        Assert.Equal("https://partner-a.example/headphones-x", offer.Url);
    }

    [Fact(DisplayName = "Формат провайдера B превращается в Offer")]
    public void AdapterBProducesOffer()
    {
        const string json =
            """
            {
                "items": [
                    {
                        "name": "Наушники X (b)",
                        "cost": { "amount": 739000, "currencyCode": "RUB" },
                        "shipping": { "days": 5 },
                        "available": true,
                        "url": "http://localhost:8085/provider-b/offers"
                    }
                ]
            }
            """;

        var offer = Assert.Single(
            ProviderBLoader.LoadB(json, "provider-b", "headphones-x"));

        Assert.Equal("headphones-x", offer.ProductId);
        Assert.Equal("provider-b", offer.ProviderId);
        Assert.Equal("Наушники X (b)", offer.Title);
        Assert.Equal(739_000L, offer.Price.AmountMinor);
        Assert.Equal("RUB", offer.Price.Currency);
        Assert.Equal(5, offer.DeliveryDays);
        Assert.True(offer.Available);
        Assert.Equal("http://localhost:8085/provider-b/offers", offer.Url);
    }

    [Fact(DisplayName = "Формат провайдера C превращается в Offer")]
    public void AdapterCProducesOffer()
    {
        const string json =
            """
            {
                "offers": [
                    {
                        "caption": "Наушники X (c)",
                        "price_rub_minor": 739000,
                        "in_stock": true,
                        "delivery_days": 3,
                        "deeplink": "http://localhost:8085/provider-c/offers"
                    }
                ]
            }
            """;

        var offer = Assert.Single(
            ProviderCLoader.LoadC(json, "provider-c", "headphones-x"));

        Assert.Equal("headphones-x", offer.ProductId);
        Assert.Equal("provider-c", offer.ProviderId);
        Assert.Equal("Наушники X (c)", offer.Title);
        Assert.Equal(739_000L, offer.Price.AmountMinor);
        Assert.Equal("RUB", offer.Price.Currency);
        Assert.Equal(3, offer.DeliveryDays);
        Assert.True(offer.Available);
        Assert.Equal("http://localhost:8085/provider-c/offers", offer.Url);
    }

    [Fact(DisplayName = "Битый JSON не роняет адаптер")]
    public void InvalidJsonDoesNotCrash()
    {
        const string json =
            """
            {
                "title": "Наушники X (a)",
                "price": 749000
                "currency": "RUB",
                "deliveryDays": 2,
                "inStock": true,
                "link": "http://localhost:8085/provider-a/offers"
            }
            """;

        Assert.ThrowsAny<JsonException>(() => ProviderALoader.LoadA(json, "provider-a", "headphones-x"));
    }
}