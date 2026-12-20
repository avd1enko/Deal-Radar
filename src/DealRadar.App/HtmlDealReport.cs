using System.Net;
using System.Text;
using DealRadar.App.Domain;

namespace DealRadar.App;

internal static class HtmlDealReport
{
    public static string Build(DealReport report)
    {
        var html = new StringBuilder();
        html.AppendLine("""
            <!doctype html>
            <html lang="ru">
            <head>
                <meta charset="utf-8">
                <title>DealRadar</title>
            </head>
            <body>
            <h1>DealRadar</h1>
            """);

        html.AppendLine($"<p>Запуск: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC</p>");
        html.AppendLine($"<p>Статус: {WebUtility.HtmlEncode(report.Status)}</p>");

        html.AppendLine("<h2>Товары и лучшие предложения</h2><ul>");
        foreach (var product in report.Products)
        {
            report.BestOffer.TryGetValue(product.Id, out var bestOffer);

            string best = bestOffer is null
                ? "нет подходящего предложения"
                : $"{bestOffer.ProviderId}, {bestOffer.Price}";

            AddItem(html, $"{product.Id}: целевая цена {product.TargetPriceMinor / 100m:F2}, лучшее предложение: {best}");
        }

        html.AppendLine("</ul><h2>Все предложения</h2><ul>");
        foreach (var offer in report.Offers)
        {
            string availability = offer.Available ? "в наличии" : "нет в наличии";
            AddItem(html, $"{offer.ProductId}: {offer.ProviderId}, {offer.Title}, {offer.Price}, " +
                $"{availability}, доставка {offer.DeliveryDays} дн., {offer.Url}");
        }

        html.AppendLine("</ul><h2>Алерты</h2><ul>");
        foreach (var alert in report.Alerts)
        {
            AddItem(html, $"{alert.Type}: {alert.ProductId}, {alert.ProviderId}, {alert.Price}");
        }

        html.AppendLine("</ul><h2>Ошибки провайдеров</h2><ul>");
        foreach (var error in report.ProviderErrors)
        {
            AddItem(html, $"{error.ProductId}, {error.ProviderId}: {error.Message}");
        }

        html.AppendLine("</ul></body></html>");
        return html.ToString();
    }

    private static void AddItem(StringBuilder html, string text)
    {
        html.AppendLine($"<li>{WebUtility.HtmlEncode(text)}</li>");
    }
}