using DealRadar.App.DealService;
using DealRadar.App.Domain;

namespace DealRadar.App;

internal static class DealSearchCommand
{
    public static async Task<int> RunAsync(CliArguments cliArgs, ConfigModel config)
    {
        var products = config.Products;
        if (cliArgs.Product is not null)
        {
            var product = products.FirstOrDefault(p => p.Id == cliArgs.Product);
            if (product is null)
            {
                Console.Error.WriteLine($"Неизвестный товар: {cliArgs.Product}");
                return 2;
            }

            products = [product];
        }

        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMilliseconds(config.TimeoutMs)
        };

        var dealFinder = new DealFinder(httpClient, config);
        bool hasSuccessfulResponse = false;

        foreach (var product in products)
        {
            if (products.Length > 1)
            {
                Console.WriteLine(product.Id);
            }

            var (bestOffer, providerErrors, allProvidersFailed) = await dealFinder.FindAsync(product);

            foreach (var error in providerErrors)
            {
                Console.Error.WriteLine($"{error.ProviderId}: {error.Message}");
            }

            if (allProvidersFailed)
            {
                continue;
            }

            hasSuccessfulResponse = true;

            if (bestOffer is not null)
            {
                decimal price = bestOffer.Price.AmountMinor / 100m;
                Console.WriteLine($"Лучшее предложение: {bestOffer.ProviderId} = {price:F2} {bestOffer.Price.Currency}");
            }
            else
            {
                Console.WriteLine("Подходящих предложений нет");
            }
        }

        return hasSuccessfulResponse ? 0 : 1;
    }
}