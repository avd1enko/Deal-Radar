using System.Text.Json;
using DealRadar.App.Clients;
using DealRadar.App.Parsers;
using DealRadar.App.Parsers.Loaders;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;
using DealRadar.App.Mock;

// Точка входа в DealRadar.

// TODO: разобрать аргументы (--config, --product, --all, --notify-file, ...),
//       прочитать JSON-конфиг, опросить провайдеров, выбрать лучшее предложение,
//       поднять алерты и сформировать отчёт.
// Готовый mock-сервер партнёров можно запустить так:
//   dotnet run --project src/DealRadar.App -- --mock-server [--port 8085]
if (args.Length == 1 && args[0] == "--help")
{
    Console.WriteLine("Deal radar - поиск лучшей цены");
    return 0;
}

if (args.Length > 0 && args[0] == "--mock-server")
{
    var port = MockPartnerServer.DefaultPort;
    for (var i = 1; i < args.Length - 1; i++)
    {
        if (args[i] == "--port" && int.TryParse(args[i + 1], out var p))
        {
            port = p;
        }
    }

    using var server = MockPartnerServer.Start(port);
    Console.WriteLine($"Mock-сервер партнёров слушает http://localhost:{server.Port}");
    Console.WriteLine("Справка и список товаров: http://localhost:" + server.Port + "/");
    Console.WriteLine("Остановить: Ctrl+C");
    Console.ReadLine();
    return 0;
}

CliArguments cliArgs;
ConfigModel jsonConfig;

try
{
    cliArgs = CliParser.Parse(args);
    jsonConfig = JsonConfigLoader.Load(cliArgs.Config);

}
catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is JsonException)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

var product = jsonConfig.Products.FirstOrDefault(p => p.Id == cliArgs.Product);
if (product is null)
{
    return 2;
}

using var httpClient = new HttpClient { Timeout = TimeSpan.FromMilliseconds(jsonConfig.TimeoutMs) };
var tasks = new List<Task<ProviderResult>>();
foreach (var provider in jsonConfig.Providers)
{
    tasks.Add(OfferApiClient.GetProviderOffersAsync(httpClient, provider, product, jsonConfig.RetryCount));
}

var results = await Task.WhenAll(tasks);
var providerErrors = CollectAndPrintProviderErrors(results);

if (providerErrors.Count == results.Length)
{
    return 1;
}

var bestOffer = OfferSelector.FindBest(results.SelectMany(result => result.Offers), jsonConfig.Currency);

if (bestOffer is not null)
{
    decimal price = bestOffer.Price.AmountMinor / 100m;
    Console.WriteLine($"Лучшее предложение: {bestOffer.ProviderId} = {price:F2} {bestOffer.Price.Currency}");
}
else
{
    Console.WriteLine("Подходящих предложений нет");
}
return 0;

static List<ProviderError> CollectAndPrintProviderErrors(IReadOnlyList<ProviderResult> results)
{
    var errors = new List<ProviderError>();

    foreach (var result in results)
    {
        if (result.Error is not null)
        {
            errors.Add(result.Error);
            Console.Error.WriteLine($"{result.Error.ProviderId}: {result.Error.Message}");
        }
    }

    return errors;
}