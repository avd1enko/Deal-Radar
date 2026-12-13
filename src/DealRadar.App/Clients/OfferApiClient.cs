using System.Text.Json;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;
using DealRadar.App.Parsers.Loaders;

namespace DealRadar.App.Clients;

public class OfferApiClient
{
    public static async Task<ProviderResult> GetProviderOffersAsync(HttpClient httpClient, ProviderConfig provider, ProductConfig product, int retryCount)
    {
        try
        {
            var json = await GetOfferJsonAsync(httpClient, provider, product, retryCount);
            IReadOnlyList<OfferModel> providerOffers = provider.Id switch
            {
                "provider-a" => new[] { ProviderALoader.LoadA(json, provider.Id, product.Id) },
                "provider-b" => ProviderBLoader.LoadB(json, provider.Id, product.Id),
                "provider-c" => ProviderCLoader.LoadC(json, provider.Id, product.Id),
                _ => throw new ArgumentException($"Unknown provider {provider.Id}")
            };

            return new ProviderResult(providerOffers, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or ArgumentException or OperationCanceledException)
        {
            return new ProviderResult(Array.Empty<OfferModel>(), new ProviderError(provider.Id, ex.Message));
        }
    }

    private static async Task<string> GetOfferJsonAsync(HttpClient httpClient, ProviderConfig providerConfig, ProductConfig productConfig, int retryCount)
    {
        var url = new UriBuilder(providerConfig.Url);
        var query = url.Query.TrimStart('?');
        var productQuery = $"product={Uri.EscapeDataString(productConfig.Id)}";

        if (query.Length == 0)
        {
            url.Query = productQuery;
        }
        else
        {
            url.Query = $"{query}&{productQuery}";
        }
        var retriesLeft = retryCount;

        while (true)
        {
            try
            {
                return await httpClient.GetStringAsync(url.Uri);
            }
            catch (HttpRequestException ex)
            {
                int? statusCode = (int?)ex.StatusCode;
                bool canRetry = statusCode == 429 || (statusCode >= 500 && statusCode <= 599);

                if (!canRetry || retriesLeft == 0)
                {
                    throw;
                }

                retriesLeft--;
            }
        }
    }
    public static Task<ProviderResult[]> GetAllProviderOffersAsync(
        HttpClient httpClient, ProviderConfig[] providers, ProductConfig product, int retryCount)
    {
        var tasks = new List<Task<ProviderResult>>();

        foreach (var provider in providers)
        {
            tasks.Add(GetProviderOffersAsync(httpClient, provider, product, retryCount));
        }

        return Task.WhenAll(tasks);
    }
}