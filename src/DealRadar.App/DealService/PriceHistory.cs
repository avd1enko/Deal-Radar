using System.Text.Json;
using DealRadar.App.Domain.Offer;

namespace DealRadar.App.DealService;

public class PriceHistory
{
    private readonly string _path;

    public PriceHistory(string path)
    {
        _path = path;
    }

    public async Task<long?> RecordAsync(OfferModel offer)
    {
        long? previousPrice = null;

        await foreach (var entry in ReadAsync())
        {
            if (entry.ProductId == offer.ProductId && entry.Currency == offer.Price.Currency)
            {
                previousPrice = entry.AmountMinor;
            }
        }

        var current = new PriceHistoryEntry(
            offer.ProductId, offer.Price.Currency, offer.Price.AmountMinor, DateTimeOffset.UtcNow);

        await File.AppendAllTextAsync(_path, JsonSerializer.Serialize(current) + Environment.NewLine);

        return previousPrice;
    }

    public async IAsyncEnumerable<PriceHistoryEntry> ReadAsync(DateTimeOffset? since = null)
    {
        if (!File.Exists(_path))
        {
            yield break;
        }

        await foreach (var line in File.ReadLinesAsync(_path))
        {
            var entry = JsonSerializer.Deserialize<PriceHistoryEntry>(line);
            if (entry is not null && (since is null || entry.RecordedAt >= since.Value))
            {
                yield return entry;
            }
        }
    }
}

public sealed record PriceHistoryEntry(
    string ProductId, string Currency, long AmountMinor, DateTimeOffset RecordedAt);