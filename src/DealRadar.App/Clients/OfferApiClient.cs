using System.Diagnostics;
using System.Text.Json;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;
using DealRadar.App.Parsers.Loaders;
using Microsoft.Extensions.Caching.Memory;

namespace DealRadar.App.Clients;

public class OfferApiClient
{
    private static readonly Stopwatch RequestClock = Stopwatch.StartNew();
    private static readonly TimeSpan RequestInterval = TimeSpan.FromSeconds(1);
    private static readonly Dictionary<string, TimeSpan> NextRequestAt = new();
    public static async Task<ProviderResult> GetProviderOffersAsync(HttpClient httpClient, ProviderConfig provider, ProductConfig product, int retryCount, IMemoryCache? cache = null)
    {
        var cacheVal = (provider.Id, provider.Url, product.Id);

        if (cache is not null &&
            cache.TryGetValue(cacheVal, out ProviderResult? cached) &&
            cached is not null)
        {
            return cached;
        }
        try
        {
            var json = await GetOfferJsonAsync(httpClient, provider, product, retryCount);
            IReadOnlyList<OfferModel> providerOffers = provider.Id switch
            {
                "provider-a" when json.Trim() == "{}" => [],
                "provider-a" => new[] { ProviderALoader.LoadA(json, provider.Id, product.Id) },
                "provider-b" => ProviderBLoader.LoadB(json, provider.Id, product.Id),
                "provider-c" => ProviderCLoader.LoadC(json, provider.Id, product.Id),
                _ => throw new ArgumentException($"Unknown provider {provider.Id}")
            };

            var result = new ProviderResult(providerOffers, null);
            cache?.Set(cacheVal, result, TimeSpan.FromSeconds(30));
            return result;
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
                await WaitForRequestSlotAsync(providerConfig.Id);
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
        HttpClient httpClient, ProviderConfig[] providers, ProductConfig product, int retryCount, IMemoryCache? cache = null)
    {
        var tasks = new List<Task<ProviderResult>>();

        foreach (var provider in providers)
        {
            tasks.Add(GetProviderOffersAsync(httpClient, provider, product, retryCount, cache));
        }

        return Task.WhenAll(tasks);
    }

    private static Task WaitForRequestSlotAsync(string providerId)
    {
        TimeSpan delay;

        lock (NextRequestAt)
        {
            var now = RequestClock.Elapsed;
            var nextRequest = NextRequestAt.GetValueOrDefault(providerId);
            var scheduledAt = nextRequest > now ? nextRequest : now;

            NextRequestAt[providerId] = scheduledAt + RequestInterval;
            delay = scheduledAt - now;
        }

        return Task.Delay(delay);
    }
}