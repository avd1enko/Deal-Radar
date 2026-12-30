using DealRadar.App.Domain.Offer;

namespace DealRadar.App.Domain.Providers;

public sealed record ProviderError(string ProviderId, string Message);

public sealed record ProviderResult(
    IReadOnlyList<OfferModel> Offers,
    ProviderError? Error);