using DealRadar.App.Domain.Offer;

namespace DealRadar.Tests.Mandatory.Mr2;

/// <summary>
/// Юнит-тесты MR2: правила выбора лучшего оффера. Применяются по порядку,
/// результат должен быть детерминированным:
///
/// <code>
/// 1. Только доступные офферы
/// 2. Только нужная валюта
/// 3. Минимальная цена
/// 4. При равной цене — меньший срок доставки
/// 5. При полном равенстве — лексикографически меньший providerId
/// </code>
/// </summary>
public class OfferSelectionTest
{
    [Fact(DisplayName = "Выбирается минимальная цена")]
    public void CheapestOfferWins()
    {
        var expensive = new OfferModel
        {
            ProductId = "headphones-x",
            ProviderId = "provider-a",
            Title = "Наушники X",
            Price = new Money { AmountMinor = 749_000, Currency = "RUB" },
            Url = "http://localhost:8085/provider-a/offers",
            Available = true,
            DeliveryDays = 2
        };

        var cheap = new OfferModel
        {
            ProductId = "headphones-x",
            ProviderId = "provider-b",
            Title = "Наушники X",
            Price = new Money { AmountMinor = 739_000, Currency = "RUB" },
            Url = "http://localhost:8085/provider-b/offers",
            Available = true,
            DeliveryDays = 2
        };

        var best = OfferSelector.FindBest(new[] { expensive, cheap }, "RUB");

        Assert.Equal("provider-b", best?.ProviderId);
    }

    [Fact(DisplayName = "При равной цене побеждает меньший срок доставки")]
    public void DeliveryBreaksPriceTie()
    {
        var expensive = new OfferModel
        {
            ProductId = "headphones-x",
            ProviderId = "provider-a",
            Title = "Наушники X",
            Price = new Money { AmountMinor = 739_000, Currency = "RUB" },
            Url = "http://localhost:8085/provider-a/offers",
            Available = true,
            DeliveryDays = 2
        };

        var cheap = new OfferModel
        {
            ProductId = "headphones-x",
            ProviderId = "provider-b",
            Title = "Наушники X",
            Price = new Money { AmountMinor = 739_000, Currency = "RUB" },
            Url = "http://localhost:8085/provider-b/offers",
            Available = true,
            DeliveryDays = 1
        };

        var best = OfferSelector.FindBest(new[] { expensive, cheap }, "RUB");

        Assert.Equal("provider-b", best?.ProviderId);
    }

    [Fact(DisplayName = "При полном равенстве побеждает меньший providerId")]
    public void ProviderIdBreaksFullTie()
    {
        var expensive = new OfferModel
        {
            ProductId = "headphones-x",
            ProviderId = "provider-a",
            Title = "Наушники X",
            Price = new Money { AmountMinor = 739_000, Currency = "RUB" },
            Url = "http://localhost:8085/provider-a/offers",
            Available = true,
            DeliveryDays = 1
        };

        var cheap = new OfferModel
        {
            ProductId = "headphones-x",
            ProviderId = "provider-b",
            Title = "Наушники X",
            Price = new Money { AmountMinor = 739_000, Currency = "RUB" },
            Url = "http://localhost:8085/provider-b/offers",
            Available = true,
            DeliveryDays = 1
        };

        var best = OfferSelector.FindBest(new[] { cheap, expensive }, "RUB");

        Assert.Equal("provider-a", best?.ProviderId);
    }

    [Fact(DisplayName = "Недоступные офферы не учитываются")]
    public void UnavailableOffersAreIgnored()
    {
        var expensive = new OfferModel
        {
            ProductId = "headphones-x",
            ProviderId = "provider-a",
            Title = "Наушники X",
            Price = new Money { AmountMinor = 739_000, Currency = "RUB" },
            Url = "http://localhost:8085/provider-a/offers",
            Available = true,
            DeliveryDays = 1
        };

        var cheap = new OfferModel
        {
            ProductId = "headphones-x",
            ProviderId = "provider-b",
            Title = "Наушники X",
            Price = new Money { AmountMinor = 709_000, Currency = "RUB" },
            Url = "http://localhost:8085/provider-b/offers",
            Available = false,
            DeliveryDays = 1
        };

        var best = OfferSelector.FindBest(new[] { expensive, cheap }, "RUB");

        Assert.Equal("provider-a", best?.ProviderId);
    }
}