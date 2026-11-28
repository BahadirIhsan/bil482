using IndustryApp.Application.Offers.Contracts;

namespace IndustryApp.WebApi.Contracts;

/// <summary>POST /api/offers gövdesi (endpoint 23). Usta kimliği istemciden alınmaz, token'dan okunur.</summary>
public sealed record SubmitOfferRequest(
    Guid ReportId,
    short EstimatedDays,
    string? Note,
    IReadOnlyList<PriceItemInput>? PriceItems) : ISubmitOfferRequest;

/// <summary>PUT /api/offers/{offerId} gövdesi (endpoint 24). OfferId route'tan atanır; rapor teklifin kendisinden okunur.</summary>
public sealed record UpdateOfferRequest(
    short EstimatedDays,
    string? Note,
    IReadOnlyList<PriceItemInput>? PriceItems) : IUpdateOfferRequest
{
    public Guid OfferId { get; init; }

    public Guid ReportId { get; init; }
}
