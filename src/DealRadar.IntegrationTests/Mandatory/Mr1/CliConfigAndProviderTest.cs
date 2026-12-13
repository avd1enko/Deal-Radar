using DealRadar.IntegrationTests.Support;

namespace DealRadar.IntegrationTests.Mandatory.Mr1;

/// <summary>
/// Интеграционные тесты MR1: запускают собранный исполняемый файл отдельным
/// процессом и проверяют валидацию конфига и коды возврата при некорректном
/// использовании CLI.
///
/// Разбор JSON-конфига и превращение ответа в модель проверяются юнит-тестами
/// в <c>DealRadar.Tests.Mandatory.Mr1.ConfigAndProviderTest</c>.
/// </summary>
public class CliConfigAndProviderTest
{
    [Fact(DisplayName = "Без --product и --all -> exit code 2")]
    public void MissingProductAndAllExitsWithTwo()
    {
        var result = CliRunner.Run(new[] { "--config", "config.json" });
        Assert.Equal(2, result.ExitCode);
    }

    [Fact(DisplayName = "Неизвестный товар -> exit code 2")]
    public void UnknownProductExitsWithTwo()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile,
                """
                {

                    "timeoutMs": 2000,
                    "retryCount": 2,
                    "currency": "RUB",

                    "providers": [
                    { "id": "provider-a", "url": "http://localhost:8085/provider-a/offers" }
                    ],
                    "products": [
                    { "id": "headphones-x", "targetPriceMinor": 700000 }
                    ]
                }
                """);

            var result = CliRunner.Run(new[] { "--config", tempFile, "--product", "abcProduct" });
            Assert.Equal(2, result.ExitCode);
        }
        finally { File.Delete(tempFile); }

    }

    [Fact(DisplayName = "Битый конфиг -> exit code 2")]
    public void BrokenConfigExitsWithTwo()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile,
                """
                {
                    "timeoutMs": 0,
                    "retryCount": 2,
                    "currency": "RUB",

                    "providers": [
                    { "id": "provider-a", "url": "http://localhost:8085/provider-a/offers" }
                    ],
                    "products": [
                    { "id": "headphones-x", "targetPriceMinor": 700000 }
                    ]
                }
                """);

            var result = CliRunner.Run(new[] { "--config", tempFile, "--product", "headphones-x" });
            Assert.Equal(2, result.ExitCode);
        }
        finally { File.Delete(tempFile); }
    }
}