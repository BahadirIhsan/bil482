using IndustryApp.Application.Common;
using IndustryApp.Application.Offers.Contracts;

namespace IndustryApp.Application.Offers;

/// <summary>
/// Teklif işlemleri. Müşteri: raporun teklif listesi (UC-04, endpoint 27). Usta: teklif verme, güncelleme,
/// geri çekme, kendi teklifi ve "Tekliflerim" listesi (UC-03, endpoint 23–26, 28).
/// </summary>
public interface IOfferService
{
    Task<Result<IReadOnlyList<OfferListItemResponse>>> ListForReportAsync(IReportOffersQuery query, CancellationToken ct);

    Task<Result<OfferResponse>> SubmitAsync(ISubmitOfferRequest request, CancellationToken ct);

    Task<Result<OfferResponse>> UpdateAsync(IUpdateOfferRequest request, CancellationToken ct);

    Task<Result> WithdrawAsync(Guid offerId, CancellationToken ct);

    /// <summary>Ustanın bu rapora verdiği teklif; teklif yoksa null.</summary>
    Task<Result<OfferResponse?>> GetMyOfferForReportAsync(Guid reportId, CancellationToken ct);

    Task<Result<PagedResult<MyOfferListItemResponse>>> ListMineAsync(IMyOffersQuery query, CancellationToken ct);
}
