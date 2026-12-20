using System.Net.Http.Json;
using System.Text.Json;
using DealRadar.App.Clients;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;
using Microsoft.Extensions.Caching.Memory;

namespace DealRadar.App.DealService;

public class DealFinder
{
    private readonly HttpClient _httpClient;
    private readonly ConfigModel _config;
    private readonly IMemoryCache? _cache;

    public DealFinder(HttpClient httpClient, ConfigModel config, IMemoryCache? cache = null)
    {
        _httpClient = httpClient;
        _config = config;
        _cache = cache;
    }

    public async Task<(OfferModel? BestOffer, IReadOnlyList<OfferModel> Offers, IReadOnlyList<ProviderError> Errors, bool AllProvidersFailed)>
        FindAsync(ProductConfig product)
    {
        var results = await OfferApiClient.GetAllProviderOffersAsync(_httpClient, _config.Providers, product, _config.RetryCount, _cache);
        var errors = new List<ProviderError>();
        foreach (var result in results)
        {
            if (result.Error is not null)
            {
                errors.Add(result.Error);
            }
        }

        var allProvidersFailed = errors.Count == results.Length;
        var offers = results.SelectMany(result => result.Offers).ToArray();
        var comparableOffers = offers.ToList();

        if (_config.FxUrl is Uri fxUrl)
        {
            foreach (var offer in offers)
            {
                if (!offer.Available || offer.Price.Currency == _config.Currency)
                {
                    continue;
                }
                try
                {
                    var converted = await ConvertAsync(fxUrl, offer, _config.Currency);
                    comparableOffers.Add(converted);
                }
                catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException or OverflowException)
                {
                    errors.Add(new ProviderError(offer.ProviderId, $"FX: {ex.Message}"));
                }
            }
        }

        var bestOffer = OfferSelector.FindBest(comparableOffers, _config.Currency);
        return (bestOffer, offers, errors, allProvidersFailed);
    }

    private async Task<OfferModel> ConvertAsync(Uri fxUrl, OfferModel offer, string currency)
    {
        var from = Uri.EscapeDataString(offer.Price.Currency);
        var to = Uri.EscapeDataString(currency);
        var url = new UriBuilder(fxUrl) { Query = $"from={from}&to={to}" };

        var response = await _httpClient.GetFromJsonAsync<FxRate>(url.Uri);
        if (response is null || response.Rate <= 0)
        {
            throw new JsonException();
        }

        decimal amount = decimal.Round(offer.Price.AmountMinor * response.Rate, 0, MidpointRounding.AwayFromZero);

        return new OfferModel
        {
            ProductId = offer.ProductId,
            ProviderId = offer.ProviderId,
            Title = offer.Title,
            Price = new Money { AmountMinor = (long)amount, Currency = currency },
            Url = offer.Url,
            Available = offer.Available,
            DeliveryDays = offer.DeliveryDays
        };
    }

    private sealed record FxRate(decimal Rate);
}