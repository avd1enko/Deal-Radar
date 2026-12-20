using System.Text.Json;
using DealRadar.App.Mock;
using DealRadar.IntegrationTests.Support;

namespace DealRadar.IntegrationTests.Mandatory.Mr3;

/// <summary>
/// Интеграционные тесты MR3: запускают собранный исполняемый файл отдельным
/// процессом и проверяют уведомления в файл и полноту JSON-отчёта.
///
/// Логика алертов, истории цен и отчётов проверяется юнит-тестами в
/// <c>DealRadar.Tests.Mandatory.Mr3.AlertsAndReportTest</c>.
/// </summary>
public class CliAlertsAndReportTest
{
    [Fact(DisplayName = "Алерт + --notify-file -> файл создан, есть товар, цена, провайдер")]
    public void AlertFileIsWritten()
    {
        using var server = MockPartnerServer.Start(0);
        var tempDir = Directory.CreateTempSubdirectory();

        try
        {
            var configPath = WriteConfig(tempDir.FullName, server.Port);

            var result = CliRunner.Run(
                workingDirectory: tempDir.FullName,
                stdin: null,
                args: ["--config", configPath, "--product", "coffee-machine", "--notify-file", "alerts.log"]);

            Assert.Equal(0, result.ExitCode);

            var alertPath = Path.Combine(tempDir.FullName, "alerts.log");
            Assert.Contains(
                "target_price_reached: coffee-machine provider-a 34900.00 RUB",
                File.ReadAllText(alertPath));
        }
        finally
        {
            tempDir.Delete(recursive: true);
        }
    }

    [Fact(DisplayName = "JSON-отчёт содержит все обязательные поля")]
    public void JsonReportHasAllRequiredFields()
    {
        using var server = MockPartnerServer.Start(0);
        var tempDir = Directory.CreateTempSubdirectory();

        try
        {
            var configPath = WriteConfig(tempDir.FullName, server.Port);
            var result = CliRunner.Run(workingDirectory: tempDir.FullName, stdin: null,
                args: ["--config", configPath, "--product", "coffee-machine"]);

            Assert.Equal(0, result.ExitCode);

            var reportPath = Path.Combine(tempDir.FullName, "report.json");
            using var report = JsonDocument.Parse(File.ReadAllText(reportPath));

            string[] fields = ["generatedAt", "products", "offers", "bestOffer", "alerts", "providerErrors", "status"];

            foreach (var field in fields)
            {
                report.RootElement.GetProperty(field);
            }
        }
        finally
        {
            tempDir.Delete(recursive: true);
        }
    }

    private static string WriteConfig(string directory, int port)
    {
        var path = Path.Combine(directory, "config.json");
        File.WriteAllText(path,
            $$"""
              {
                "timeoutMs": 2000,
                "retryCount": 0,
                "currency": "RUB",
                "providers": [
                  { "id": "provider-a", "url": "http://localhost:{{port}}/provider-a/offers" }
                ],
                "products": [
                  { "id": "coffee-machine", "targetPriceMinor": 3490000 }
                ]
              }
              """);
        return path;
    }
}