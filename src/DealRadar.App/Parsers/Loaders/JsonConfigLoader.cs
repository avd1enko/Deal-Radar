using System.Text.Json;
using DealRadar.App.Domain;

namespace DealRadar.App.Parsers.Loaders;

public static class JsonConfigLoader
{
    public static ConfigModel Load(string path)
    {
        string json = File.ReadAllText(path);

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var config = JsonSerializer.Deserialize<ConfigModel>(json, options) ?? throw new JsonException("Config is empty");

        if (config.Products is null || config.Products.Length == 0)
        {
            throw new JsonException("products must contain at least one product");
        }

        if (config.Providers is null || config.Providers.Length == 0)
        {
            throw new JsonException("must be at least one provider");
        }

        if (config.TimeoutMs <= 0)
        {
            throw new JsonException("timeoutMs must be greater than zero");
        }

        if (config.RetryCount < 0)
        {
            throw new JsonException("retryCount must be above zero");
        }

        if (string.IsNullOrWhiteSpace(config.Currency))
        {
            throw new JsonException("currency must be specified");
        }

        if (config.Products.Any(product => product is null || product.TargetPriceMinor < 0))
        {
            throw new JsonException("Each product must have a non-negative targetPriceMinor");
        }

        return config;
    }
}