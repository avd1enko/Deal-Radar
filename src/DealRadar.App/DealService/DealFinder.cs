using DealRadar.App.Clients;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;

namespace DealRadar.App.DealService;

public class DealFinder
{
    private readonly HttpClient _httpClient;
    private readonly ConfigModel _config;

    public DealFinder(HttpClient httpClient, ConfigModel config)
    {
        _httpClient = httpClient;
        _config = config;
    }

    public async Task<(OfferModel? BestOffer, IReadOnlyList<ProviderError> Errors, bool AllProvidersFailed)> FindAsync(ProductConfig product)
    {
        var results = await OfferApiClient.GetAllProviderOffersAsync(_httpClient,
            _config.Providers, product, _config.RetryCount);

        var errors = new List<ProviderError>();
        foreach (var result in results)
        {
            if (result.Error is not null)
            {
                errors.Add(result.Error);
            }
        }

        var bestOffer = OfferSelector.FindBest(results.SelectMany(result => result.Offers), _config.Currency);

        return (bestOffer, errors, errors.Count == results.Length);
    }
}