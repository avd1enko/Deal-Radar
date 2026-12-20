using DealRadar.App.DealService;
using DealRadar.App.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;

namespace DealRadar.App.HttpService;

internal static class DealHttpService
{
    public static async Task RunAsync(ConfigModel config)
    {
        var builder = WebApplication.CreateSlimBuilder();
        var app = builder.Build();

        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMilliseconds(config.TimeoutMs)
        };

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var finder = new DealFinder(httpClient, config, cache);
        app.MapGet("/check", async (string? product) =>
        {
            if (string.IsNullOrWhiteSpace(product))
            {
                return Results.BadRequest("Укажи product");
            }

            var selectedProduct = config.Products.FirstOrDefault(p => p.Id == product);
            if (selectedProduct is null)
            {
                return Results.NotFound($"Неизвестный товар {product}");
            }

            var (bestOffer, offers, providerErrors, allProvidersFailed) =
                await finder.FindAsync(selectedProduct);

            var statusCode = allProvidersFailed ? StatusCodes.Status502BadGateway : StatusCodes.Status200OK;

            return Results.Json(new
            {
                productId = selectedProduct.Id,
                offers,
                bestOffer,
                providerErrors
            }, statusCode: statusCode);
        });
        await app.RunAsync("http://127.0.0.1:8086");
    }
}