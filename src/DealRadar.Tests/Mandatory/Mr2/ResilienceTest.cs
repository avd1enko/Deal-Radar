using System.Diagnostics;
using DealRadar.App.Clients;
using DealRadar.App.Domain;
using DealRadar.App.Mock;

namespace DealRadar.Tests.Mandatory.Mr2;

/// <summary>
/// Юнит-тесты MR2: устойчивость — параллельные запросы, timeout, retry,
/// частичная деградация. Для этого поднимается готовый mock-сервер
/// (<c>DealRadar.App.Mock.MockPartnerServer</c>) прямо из кода.
/// </summary>
public class ResilienceTest
{
    [Fact(DisplayName = "Долгий провайдер уходит в timeout, остальные обработаны")]
    public async Task SlowProviderIsTimedOut()
    {
        using var server = MockPartnerServer.Start(0);
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };

        var product = new ProductConfig("headphones-x", 700000);
        var slowProvider = new ProviderConfig(
            "provider-b", $"http://127.0.0.1:{server.Port}/provider-b/offers?mode=slow");
        var fastProvider = new ProviderConfig(
            "provider-a", $"http://127.0.0.1:{server.Port}/provider-a/offers");

        var slowTask = OfferApiClient.GetProviderOffersAsync(httpClient, slowProvider, product, 0);
        var fastTask = OfferApiClient.GetProviderOffersAsync(httpClient, fastProvider, product, 0);

        var slowResult = await slowTask;
        var fastResult = await fastTask;

        Assert.Contains("HttpClient.Timeout", slowResult.Error?.Message ?? "");
        Assert.Single(fastResult.Offers);
    }

    [Fact(DisplayName = "Первый ответ 500, второй 200 — оффер в результате")]
    public async Task RetryRecoversFromServerError()
    {
        using var server = MockPartnerServer.Start(0);
        var handler = new FailFirstRequestHandler
        {
            InnerHandler = new HttpClientHandler()
        };
        using var httpClient = new HttpClient(handler);

        var provider = new ProviderConfig(
            "provider-a", $"http://127.0.0.1:{server.Port}/provider-a/offers");
        var product = new ProductConfig("headphones-x", 700000);

        var result = await OfferApiClient.GetProviderOffersAsync(
            httpClient, provider, product, retryCount: 1);

        Assert.Equal(2, handler.RequestCount);
        Assert.Null(result.Error);
        Assert.Single(result.Offers);
    }

    [Fact(DisplayName = "Ошибка 429 не теряется")]
    public async Task TooManyRequestsIsReported()
    {
        using var server = MockPartnerServer.Start(0);
        using var httpClient = new HttpClient();

        var provider = new ProviderConfig(
            "provider-a", $"http://127.0.0.1:{server.Port}/provider-a/offers?mode=429");
        var product = new ProductConfig("headphones-x", 700000);

        var result = await OfferApiClient.GetProviderOffersAsync(
            httpClient, provider, product, retryCount: 0);

        Assert.Contains("429", result.Error?.Message ?? "");
    }

    [Fact(DisplayName = "Деградация: A и C работают, B отвечает 500 — запуск успешен")]
    public async Task PartialDegradationStillSucceeds()
    {
        using var server = MockPartnerServer.Start(0);
        using var httpClient = new HttpClient();

        var url = $"http://127.0.0.1:{server.Port}";
        var product = new ProductConfig("headphones-x", 700000);
        var providerA = new ProviderConfig("provider-a", $"{url}/provider-a/offers");
        var providerB = new ProviderConfig("provider-b", $"{url}/provider-b/offers?mode=500");
        var providerC = new ProviderConfig("provider-c", $"{url}/provider-c/offers");

        var results = await Task.WhenAll(
            OfferApiClient.GetProviderOffersAsync(httpClient, providerA, product, 0),
            OfferApiClient.GetProviderOffersAsync(httpClient, providerB, product, 0),
            OfferApiClient.GetProviderOffersAsync(httpClient, providerC, product, 0));

        Assert.Single(results[0].Offers);
        Assert.Contains("500", results[1].Error?.Message ?? "");
        Assert.Single(results[2].Offers);
    }

    [Fact(DisplayName = "Провайдеры опрашиваются параллельно")]
    public async Task ProvidersAreQueriedInParallel()
    {
        using var server = MockPartnerServer.Start(0);
        using var httpClient = new HttpClient();

        var url = $"http://127.0.0.1:{server.Port}";
        var product = new ProductConfig("headphones-x", 700000);
        var providers = new[]
        {
            new ProviderConfig("provider-a", $"{url}/provider-a/offers?mode=slow"),
            new ProviderConfig("provider-b", $"{url}/provider-b/offers?mode=slow")
        };

        var stopwatch = Stopwatch.StartNew();
        var results = await OfferApiClient.GetAllProviderOffersAsync(
            httpClient, providers, product, retryCount: 0);
        stopwatch.Stop();

        Assert.Equal(2, results.Sum(result => result.Offers.Count));
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(8));
    }
    private sealed class FailFirstRequestHandler : DelegatingHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;

            if (RequestCount == 1)
            {
                var url = new UriBuilder(request.RequestUri!);
                url.Query = $"{url.Query.TrimStart('?')}&mode=500";
                request.RequestUri = url.Uri;
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}