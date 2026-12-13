using System.Text.Json;
using DealRadar.App.Parsers.Loaders;

namespace DealRadar.Tests.Mandatory.Mr1;

/// <summary>
/// Юнит-тесты MR1: валидация конфига и превращение ответа одного провайдера
/// в доменную модель. Вызывают классы приложения напрямую, без запуска
/// исполняемого файла.
///
/// CLI-поведение проверяется интеграционными тестами в
/// <c>DealRadar.IntegrationTests.Mandatory.Mr1.CliConfigAndProviderTest</c>.
/// </summary>
public class ConfigAndProviderTest
{
    [Fact(DisplayName = "Пустые products/providers отклоняются")]
    public void EmptyProductsOrProvidersAreRejected()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile,
                """
                {

                    "timeoutMs": 2000,
                    "retryCount": 2,
                    "currency": "RUB",

                    "providers": [],
                    "products": []
                }
                """);

            Assert.Throws<JsonException>(() => JsonConfigLoader.Load(tempFile));
        }
        finally { File.Delete(tempFile); }
    }

    [Fact(DisplayName = "timeoutMs <= 0 и retryCount < 0 отклоняются")]
    public void InvalidTimeoutOrRetryIsRejected()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile,
                """
                {

                    "timeoutMs": 0,
                    "retryCount": -1,
                    "currency": "RUB",

                    "providers": [
                    { "id": "provider-a", "url": "http://localhost:8085/provider-a/offers" }
                    ],
                    "products": [
                    { "id": "headphones-x", "targetPriceMinor": 700000 }
                    ]
                }
                """);

            Assert.Throws<JsonException>(() => JsonConfigLoader.Load(tempFile));
        }
        finally { File.Delete(tempFile); }
    }

    [Fact(DisplayName = "Отрицательная цена и пустая валюта отклоняются")]
    public void InvalidMoneyIsRejected()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile,
                """
                {

                    "timeoutMs": 2000,
                    "retryCount": 2,
                    "currency": "",

                    "providers": [
                    { "id": "provider-a", "url": "http://localhost:8085/provider-a/offers" }
                    ],
                    "products": [
                    { "id": "headphones-x", "targetPriceMinor": -100 }
                    ]
                }
                """);

            Assert.Throws<JsonException>(() => JsonConfigLoader.Load(tempFile));
        }
        finally { File.Delete(tempFile); }
    }

    [Fact(DisplayName = "Ответ одного провайдера превращается в Offer")]
    public void SingleProviderResponseBecomesOffer()
    {
        const string productJson =
            """
            {
                "title": "Наушники X",
                "price": 700,
                "currency": "USD",
                "deliveryDays": 2,
                "inStock": true,
                "link": "http://localhost:8085/provider-a/offers"
            }
            """;

        var offer = ProviderResponseLoader.Load(productJson, provider: "provider-a", product: "headphones-x");

        Assert.Equal("headphones-x", offer.ProductId);
        Assert.Equal("provider-a", offer.ProviderId);
        Assert.Equal("Наушники X", offer.Title);
        Assert.Equal(700L, offer.Price.AmountMinor);
        Assert.Equal("USD", offer.Price.Currency);
        Assert.Equal(2, offer.DeliveryDays);
        Assert.True(offer.Available);
        Assert.Equal("http://localhost:8085/provider-a/offers", offer.Url);
    }
}