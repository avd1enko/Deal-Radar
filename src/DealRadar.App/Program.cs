using System.Text.Json;
using DealRadar.App.Parsers;
using DealRadar.App.Parsers.Loaders;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;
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

var provider = jsonConfig.Providers.First(p => p.Id == "provider-a");
var product = jsonConfig.Products.FirstOrDefault(p => p.Id == cliArgs.Product);
if (product is null)
{
    return 2;
}


async Task<string> GetOfferJsonAsync(HttpClient httpClient, ProviderConfig providerConfig, ProductConfig productConfig)
{
    var url = new UriBuilder(providerConfig.Url) { Query = $"product={Uri.EscapeDataString(productConfig.Id)}" };
    return await httpClient.GetStringAsync(url.Uri);
}

using var httpClient = new HttpClient();
string productJson = await GetOfferJsonAsync(httpClient, provider, product);
var offer = ProviderResponseLoader.Load(productJson, provider.Id, product.Id);

if (offer.Available && offer.Price.Currency == jsonConfig.Currency)
{
    decimal price = offer.Price.AmountMinor / 100m;
    Console.WriteLine($"Лучшее предложение: {offer.ProviderId} = {price:F2} {offer.Price.Currency}");
}
else
{
    Console.WriteLine("Подходящих предложений нет");
}
return 0;