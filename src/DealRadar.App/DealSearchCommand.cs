using System.Net.Http.Json;
using System.Text.Json;
using DealRadar.App.DealService;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;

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
        var priceHistory = new PriceHistory("price-history.jsonl");

        var generatedAt = DateTimeOffset.UtcNow;
        var alerts = new List<PriceAlert>();
        var offers = new List<OfferModel>();
        var bestOffers = new Dictionary<string, OfferModel?>();
        var reportErrors = new List<ReportProviderError>();
        foreach (var product in products)
        {
            if (products.Length > 1)
            {
                Console.WriteLine(product.Id);
            }

            var (bestOffer, productOffers, providerErrors, allProvidersFailed) = await dealFinder.FindAsync(product);

            offers.AddRange(productOffers);
            bestOffers[product.Id] = bestOffer;

            foreach (var error in providerErrors)
            {
                reportErrors.Add(new ReportProviderError(product.Id, error.ProviderId, error.Message));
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
                long? previousPrice;
                try
                {
                    previousPrice = await priceHistory.RecordAsync(bestOffer);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
                {
                    Console.Error.WriteLine(ex.Message);
                    return 1;
                }

                var priceDropAlert = PriceAlertRules.CheckPriceDrop(product.Id, bestOffer.ProviderId, bestOffer.Price, previousPrice);

                if (priceDropAlert is not null)
                {
                    alerts.Add(priceDropAlert);
                    Console.WriteLine($"{priceDropAlert.Type}: {priceDropAlert.ProductId}");
                }
                var targetAlert = PriceAlertRules.CheckTargetPrice(product, bestOffer.ProviderId, bestOffer.Price);
                if (targetAlert is not null)
                {
                    alerts.Add(targetAlert);
                    Console.WriteLine($"{targetAlert.Type}: {targetAlert.ProductId}");
                }
            }
            else
            {
                Console.WriteLine("Подходящих предложений нет");
            }
        }

        var report = new DealReport(
            generatedAt,
            products,
            offers,
            bestOffers,
            alerts,
            reportErrors,
            hasSuccessfulResponse ? "success" : "failed");

        try
        {
            await DealSearchFiles.AppendAlertsAsync(cliArgs.NotifyFile, alerts);
            await DealSearchFiles.WriteJsonReportAsync("report.json", report);
            await DealSearchFiles.WriteMarkdownReportAsync("report.md", report, priceHistory.ReadAsync(generatedAt.AddDays(-7)));
            await File.WriteAllTextAsync("report.html", HtmlDealReport.Build(report));
            if (cliArgs.WebhookUrl is not null && alerts.Count > 0)
            {
                using var response = await httpClient.PostAsJsonAsync(cliArgs.WebhookUrl, alerts);
                response.EnsureSuccessStatusCode();
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or HttpRequestException or OperationCanceledException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        return hasSuccessfulResponse ? 0 : 1;
    }
}