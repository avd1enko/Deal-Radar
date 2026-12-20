namespace DealRadar.App.Domain;

public sealed class CliArguments
{
    public required string Config { get; init; }
    public string? Product { get; init; }
    public bool All { get; init; }
    public string? NotifyFile { get; init; }
    public string? WebhookUrl { get; init; }
    public bool Server { get; init; }
}