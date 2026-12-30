using DealRadar.App.Mock;
using DealRadar.IntegrationTests.Support;

namespace DealRadar.IntegrationTests.Mandatory.Mr2;

/// <summary>
/// Интеграционные тесты MR2: запускают собранный исполняемый файл отдельным
/// процессом и проверяют частичную деградацию и коды возврата при опросе
/// трёх провайдеров.
///
/// Адаптеры и правила выбора лучшего оффера проверяются юнит-тестами в
/// <c>DealRadar.Tests.Mandatory.Mr2</c>.
/// </summary>
public class CliAdapterAndResilienceTest
{
    [Fact(DisplayName = "Деградация: A и C работают, B отвечает 500 -> exit code 0")]
    public void DegradedRunStillSucceeds()
    {
        using var server = MockPartnerServer.Start(0);
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile,
                $$"""
                  {
                  "timeoutMs": 2000,
                  "retryCount": 2,
                  "currency": "RUB",

                  "providers": [
                  { "id": "provider-a", "url": "http://127.0.0.1:{{server.Port}}/provider-a/offers"},
                  { "id": "provider-b", "url": "http://127.0.0.1:{{server.Port}}/provider-b/offers?mode=500"},
                  { "id": "provider-c", "url": "http://127.0.0.1:{{server.Port}}/provider-c/offers"}
                  ],

                  "products": [
                  { "id": "headphones-x", "targetPriceMinor": 700000 },
                  { "id": "laptop-pro", "targetPriceMinor": 12000000 },
                  { "id": "coffee-machine", "targetPriceMinor": 3500000 }]
                  } 
                  """);
            var result = CliRunner.Run(new[] { "--config", tempFile, "--product", "headphones-x" });

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("provider-b", result.Stderr);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact(DisplayName = "Не ответил ни один провайдер -> exit code 1")]
    public void AllProvidersDownExitsWithOne()
    {
        using var server = MockPartnerServer.Start(0);
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile,
                $$"""
                  {
                  "timeoutMs": 2000,
                  "retryCount": 2,
                  "currency": "RUB",

                  "providers": [
                  { "id": "provider-a", "url": "http://127.0.0.1:{{server.Port}}/provider-a/offers?mode=500"},
                  { "id": "provider-b", "url": "http://127.0.0.1:{{server.Port}}/provider-b/offers?mode=500"},
                  { "id": "provider-c", "url": "http://127.0.0.1:{{server.Port}}/provider-c/offers?mode=500"}
                  ],

                  "products": [
                  { "id": "headphones-x", "targetPriceMinor": 700000 },
                  { "id": "laptop-pro", "targetPriceMinor": 12000000 },
                  { "id": "coffee-machine", "targetPriceMinor": 3500000 }]
                  } 
                  """);
            var result = CliRunner.Run(new[] { "--config", tempFile, "--product", "headphones-x" });

            Assert.Equal(1, result.ExitCode);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact(DisplayName = "Отчёт по товару содержит лучшее предложение")]
    public void ReportContainsBestOfferForProduct()
    {
        using var server = MockPartnerServer.Start(0);
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile,
                $$"""
                  {
                  "timeoutMs": 2000,
                  "retryCount": 2,
                  "currency": "RUB",

                  "providers": [
                  { "id": "provider-a", "url": "http://127.0.0.1:{{server.Port}}/provider-a/offers"},
                  { "id": "provider-b", "url": "http://127.0.0.1:{{server.Port}}/provider-b/offers"},
                  { "id": "provider-c", "url": "http://127.0.0.1:{{server.Port}}/provider-c/offers"}
                  ],

                  "products": [
                  { "id": "headphones-x", "targetPriceMinor": 700000 },
                  { "id": "laptop-pro", "targetPriceMinor": 12000000 },
                  { "id": "coffee-machine", "targetPriceMinor": 3500000 }]
                  } 
                  """);
            var result = CliRunner.Run(new[] { "--config", tempFile, "--product", "headphones-x" });

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("Лучшее предложение: provider-c", result.Stdout);
            Assert.Contains("7390.00 RUB", result.Stdout);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }
}