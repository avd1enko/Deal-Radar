using DealRadar.App.Domain;

namespace DealRadar.App.Parsers;

public static class CliParser
{

    public static CliArguments Parse(string[] args)
    {
        string? config = null;
        string? product = null;
        bool all = false;
        string? notifyFile = null;
        
        if (args.Length == 0)
        {
            throw new ArgumentException("No arguments provided");
        }

        for (int i = 0; i < args.Length; i++)
        {
            string option = args[i];
            if (option == "--all")
            {
                all = true;
                continue;
            }
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--") || string.IsNullOrWhiteSpace(args[i + 1]))
            {
                throw new ArgumentException($"Expected a value for {option}");
            }
            var value = args[i + 1];
            i++;
            _ = option switch
            {
                "--config" => config = value,
                "--product" => product = value,
                "--notify-file" => notifyFile = value,
                _ => throw new ArgumentException("Unexpected argument")
            };
        }
        if (config is null)
        {
            throw new ArgumentException("--config is required");
        }

        if (product is null && !all)
        {
            throw new ArgumentException("Either --product or -all required");
        }
        return new CliArguments { Config = config, Product = product, All = all, NotifyFile = notifyFile };
    }
}