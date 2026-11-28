using IndustryApp.Application.Common;
using IndustryApp.Domain.Offers;

namespace IndustryApp.Application.Offers.Contracts;

/// <summary>Teklifin fiyat kalemi girdisi. En az bir Labor (işçilik) kalemi zorunludur.</summary>
public sealed record PriceItemInput(PriceItemType ItemType, string? Description, decimal Amount);

/// <summary>Teklif verme isteği (endpoint 23). Usta kimliği istemciden alınmaz, token'dan okunur.</summary>
public interface ISubmitOfferRequest
{
    Guid ReportId { get; }

    short EstimatedDays { get; }

    string? Note { get; }

    IReadOnlyList<PriceItemInput>? PriceItems { get; }
}

/// <summary>Teklif güncelleme isteği (endpoint 24). OfferId route'tan gelir.</summary>
public interface IUpdateOfferRequest : ISubmitOfferRequest
{
    Guid OfferId { get; }
}

/// <summary>Ustanın "Tekliflerim" sorgusu (endpoint 26); Status null ise tüm durumlar.</summary>
public interface IMyOffersQuery : IPagedQuery
{
    OfferStatus? Status { get; }
}

/// <summary>Ustanın kendi teklifi (endpoint 23, 24, 28). Başka ustaların teklifleri hiçbir zaman bu modelle dönmez (K-06).</summary>
public sealed record OfferResponse(
    Guid Id,
    Guid ReportId,
    decimal TotalPrice,
    string Currency,
    short EstimatedDays,
    string? Note,
    OfferStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<OfferPriceLineResponse> PriceItems)
{
    public static OfferResponse From(Offer offer) => new(
        offer.Id,
        offer.ReportId,
        offer.TotalPrice,
        offer.Currency,
        offer.EstimatedDays,
        offer.Note,
        offer.Status,
        offer.CreatedAt,
        offer.UpdatedAt,
        offer.PriceItems
            .OrderBy(p => p.SortOrder)
            .Select(p => new OfferPriceLineResponse(p.ItemType, p.Description, p.Amount))
            .ToList());
}
