using System.Text.Json;
using DealRadar.App;
using DealRadar.App.DealService;
using DealRadar.App.Domain;
using DealRadar.App.Domain.Offer;
using DealRadar.App.Mock;
using DealRadar.IntegrationTests.Support;

namespace DealRadar.Tests.Mandatory.Mr3;

/// <summary>
/// Юнит-тесты MR3: алерты, локальная история цен, отчёты, уведомления в файл
/// и коды возврата.
///
/// CLI-поведение (коды возврата, созданные файлы) проверяется интеграционными
/// тестами в <c>DealRadar.IntegrationTests.Mandatory.Mr3.CliAlertsAndReportTest</c>.
/// </summary>
public class AlertsAndReportTest
{
    [Fact(DisplayName = "Цена <= целевой -> алерт target_price_reached")]
    public void TargetPriceAlertIsRaised()
    {
        var product = new ProductConfig("coffee-machine", 3490000);
        var price = new Money { AmountMinor = 3490000, Currency = "RUB" };
        var alert = PriceAlertRules.CheckTargetPrice(product, "provider-a", price);
        Assert.Equal("target_price_reached", alert?.Type);
    }

    [Fact(DisplayName = "Цена ниже предыдущей -> алерт price_drop")]
    public void PriceDropAlertIsRaised()
    {
        var price = new Money { AmountMinor = 3400000, Currency = "RUB" };
        var alert = PriceAlertRules.CheckPriceDrop("coffee-machine", "provider-a", price, 3500000);

        Assert.Equal("price_drop", alert?.Type);
    }

    [Fact(DisplayName = "История создаётся, дополняется, отдаёт предыдущую лучшую цену")]
    public async Task PriceHistoryIsPersisted()
    {
        var tempDir = Directory.CreateTempSubdirectory();

        try
        {
            var path = Path.Combine(tempDir.FullName, "price-history.jsonl");
            var history = new PriceHistory(path);

            var firstPreviousPrice = await history.RecordAsync(CreateOffer(3500000));
            Assert.Null(firstPreviousPrice);
            Assert.True(File.Exists(path));

            var previousPrice = await history.RecordAsync(CreateOffer(3400000));
            Assert.Equal(3500000L, previousPrice);
            Assert.Equal(2, File.ReadAllLines(path).Length);
        }
        finally
        {
            tempDir.Delete(recursive: true);
        }
    }

    [Fact(DisplayName = "JSON-отчёт содержит все обязательные поля")]
    public async Task JsonReportIsComplete()
    {
        var generatedAt = DateTimeOffset.UtcNow;
        var offer = CreateOffer(3490000);
        var report = new DealReport(
            GeneratedAt: generatedAt,
            Products: [new ProductConfig("coffee-machine", 3500000)],
            Offers: [offer],
            BestOffer: new Dictionary<string, OfferModel?> { ["coffee-machine"] = offer },
            Alerts: [],
            ProviderErrors: [],
            Status: "success");

        var path = Path.GetTempFileName();

        try
        {
            await DealSearchFiles.WriteJsonReportAsync(path, report);

            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var json = document.RootElement;
            string[] fields = ["generatedAt", "products", "offers", "bestOffer", "alerts", "providerErrors", "status"];

            foreach (var field in fields)
            {
                json.GetProperty(field);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact(DisplayName = "Алерт + --notify-file -> файл с товаром, ценой и провайдером")]
    public async Task NotificationFileIsWritten()
    {
        var tempDir = Directory.CreateTempSubdirectory();

        try
        {
            var path = Path.Combine(tempDir.FullName, "alerts.log");
            var price = new Money { AmountMinor = 3490000, Currency = "RUB" };
            var alert = new PriceAlert("target_price_reached", "coffee-machine", "provider-a", price);

            await DealSearchFiles.AppendAlertsAsync(path, [alert]);

            Assert.Contains("target_price_reached: coffee-machine provider-a 34900.00 RUB", File.ReadAllText(path));
        }
        finally
        {
            tempDir.Delete(recursive: true);
        }
    }

    [Fact(DisplayName = "0 при частичной деградации, 2 при некорректном использовании")]
    public void ExitCodesFollowTheContract()
    {
        using var server = MockPartnerServer.Start(0);
        var tempDir = Directory.CreateTempSubdirectory();

        try
        {
            var configPath = WriteConfig(tempDir.FullName, server.Port, withFailedProvider: true);

            var partial = CliRunner.Run(
                workingDirectory: tempDir.FullName,
                stdin: null,
                args: ["--config", configPath, "--product", "coffee-machine"]);

            Assert.Equal(0, partial.ExitCode);
            Assert.Contains("provider-b", partial.Stderr);

            var invalid = CliRunner.Run(new[] { "--config", configPath });

            Assert.Equal(2, invalid.ExitCode);
        }
        finally
        {
            tempDir.Delete(recursive: true);
        }
    }

    private static OfferModel CreateOffer(long amountMinor)
    {
        return new OfferModel
        {
            ProductId = "coffee-machine",
            ProviderId = "provider-a",
            Title = "Кофемашина",
            Price = new Money { AmountMinor = amountMinor, Currency = "RUB" },
            Url = "https://partner-a.example/coffee-machine",
            Available = true,
            DeliveryDays = 3
        };
    }

    private static string WriteConfig(string directory, int port, bool withFailedProvider = false)
    {
        var providerB = withFailedProvider ? $$""", { "id": "provider-b", "url": "http://localhost:{{port}}/provider-b/offers?mode=500" }""" : "";

        var path = Path.Combine(directory, "config.json");

        File.WriteAllText(path,
            $$"""
              {
                "timeoutMs": 2000,
                "retryCount": 0,
                "currency": "RUB",
                "providers": [
                  { "id": "provider-a", "url": "http://localhost:{{port}}/provider-a/offers" }{{providerB}}
                ],
                "products": [
                  { "id": "coffee-machine", "targetPriceMinor": 3490000 }
                ]
              }
              """);

        return path;
    }
}