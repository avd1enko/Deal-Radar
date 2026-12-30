using System.Text;
using System.Text.Json;
using DealRadar.App.DealService;
using DealRadar.App.Domain;

namespace DealRadar.App;

public static class DealSearchFiles
{
    public static Task AppendAlertsAsync(string? path, IReadOnlyList<PriceAlert> alerts)
    {
        if (path is null || alerts.Count == 0)
        {
            return Task.CompletedTask;
        }

        var lines = alerts.Select(alert =>
        {
            decimal price = alert.Price.AmountMinor / 100m;
            return FormattableString.Invariant($"{alert.Type}: {alert.ProductId} {alert.ProviderId} {price:F2} {alert.Price.Currency}");
        });

        return File.AppendAllLinesAsync(path, lines);
    }

    public static Task WriteJsonReportAsync(string path, DealReport report)
    {
        var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true });

        return File.WriteAllTextAsync(path, json);
    }

    public static async Task WriteMarkdownReportAsync(string path, DealReport report, IAsyncEnumerable<PriceHistoryEntry> priceHistory)
    {
        var text = new StringBuilder();
        text.AppendLine("# DealRadar");
        text.AppendLine();
        text.AppendLine($"Запуск: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC");
        text.AppendLine($"Статус: {report.Status}");

        text.AppendLine();
        text.AppendLine("## Товары");
        text.AppendLine("| Товар | Целевая цена | Лучшее предложение |");
        text.AppendLine("| --- | ---: | --- |");

        foreach (var product in report.Products)
        {
            report.BestOffer.TryGetValue(product.Id, out var bestOffer);

            string best = bestOffer is null ? "—" : $"{bestOffer.ProviderId}, {bestOffer.Price}";

            text.AppendLine($"| {product.Id} | {product.TargetPriceMinor / 100m:F2} | {best} |");
        }

        text.AppendLine();
        text.AppendLine("## Все предложения");
        text.AppendLine("| Товар | Провайдер | Название | Цена | В наличии | Доставка, дней | URL |");
        text.AppendLine("| --- | --- | --- | ---: | --- | ---: | --- |");

        foreach (var offer in report.Offers)
        {
            string available = offer.Available ? "да" : "нет";
            text.AppendLine($"| {offer.ProductId} | {offer.ProviderId} | {offer.Title} | {offer.Price} | {available} | {offer.DeliveryDays} | {offer.Url} |");
        }

        text.AppendLine();
        text.AppendLine("## Алерты");
        text.AppendLine("| Тип | Товар | Провайдер | Цена |");
        text.AppendLine("| --- | --- | --- | ---: |");

        foreach (var alert in report.Alerts)
        {
            text.AppendLine($"| {alert.Type} | {alert.ProductId} | {alert.ProviderId} | {alert.Price} |");
        }

        text.AppendLine();
        text.AppendLine("## Ошибки провайдеров");
        text.AppendLine("| Товар | Провайдер | Ошибка |");
        text.AppendLine("| --- | --- | --- |");

        foreach (var error in report.ProviderErrors)
        {
            text.AppendLine($"| {error.ProductId} | {error.ProviderId} | {error.Message} |");
        }

        text.AppendLine();
        text.AppendLine("## Динамика цен за последние 7 дней");
        text.AppendLine("| Товар | Время (UTC) | Цена |");
        text.AppendLine("| --- | --- | ---: |");

        var productIds = report.Products.Select(product => product.Id).ToHashSet();

        await foreach (var entry in priceHistory)
        {
            if (productIds.Contains(entry.ProductId))
            {
                text.AppendLine($"| {entry.ProductId} | {entry.RecordedAt:yyyy-MM-dd HH:mm:ss} | {entry.AmountMinor / 100m:F2} {entry.Currency} |");
            }
        }
        await File.WriteAllTextAsync(path, text.ToString());
    }
}