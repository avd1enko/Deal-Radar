using DealRadar.App.Domain.Offer;

namespace DealRadar.App.Domain;

public sealed record DealReport(
    DateTimeOffset GeneratedAt,
    IReadOnlyList<ProductConfig> Products,
    IReadOnlyList<OfferModel> Offers,
    IReadOnlyDictionary<string, OfferModel?> BestOffer,
    IReadOnlyList<PriceAlert> Alerts,
    IReadOnlyList<ReportProviderError> ProviderErrors,
    string Status);

public sealed record ReportProviderError(string ProductId, string ProviderId, string Message);