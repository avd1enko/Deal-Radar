using System.Text.Json;
using DealRadar.App;
using DealRadar.App.Clients;
using DealRadar.App.DealService;
using DealRadar.App.Parsers;
using DealRadar.App.Parsers.Loaders;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Domain.Providers;
using DealRadar.App.HttpService;
using DealRadar.App.Mock;

// Точка входа в DealRadar.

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
if (cliArgs.Server)
{
    await DealHttpService.RunAsync(jsonConfig);
    return 0;
}
return await DealSearchCommand.RunAsync(cliArgs, jsonConfig);