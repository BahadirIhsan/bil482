using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Common;
using IndustryApp.Application.Offers.Contracts;
using IndustryApp.Application.Offers.Sorting;
using IndustryApp.Domain.Common;
using IndustryApp.Domain.Offers;

namespace IndustryApp.Application.Offers;

/// <summary>
/// Teklif servisi.
/// Müşteri tarafı (UC-04): strateji deseninin istemcisi (PAT-04.4); isteğin anahtarına uyan IOfferSortStrategy'yi seçer,
/// bulamazsa fiyata düşer. Sıralama repository sorgusunda SQL ORDER BY olarak çalışır. Kapalı teklif kuralı (K-06):
/// liste yalnızca rapor sahibine açıktır.
/// Usta tarafı (UC-03): teklif verme, güncelleme ve geri çekme. Fiyat Decorator zinciriyle kurulur (PAT-03.4);
/// durum kararı raporun State nesnesindedir (yalnızca Open teklif alır). Bildirimler commit sonrası olaylarla gider
/// (OfferSubmitted / OfferUpdated / OfferWithdrawn → PAT-03.1); servis bildirim kodunu bilmez.
/// </summary>
public sealed class OfferService(
    IAccidentReportRepository reports,
    IOfferRepository offers,
    IReportMatchRepository matches,
    IEnumerable<IOfferSortStrategy> strategies,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IDateTimeProvider clock) : IOfferService
{
    private const int MaxPageSize = 100;

    private readonly IReadOnlyDictionary<string, IOfferSortStrategy> _strategies =
        strategies.ToDictionary(s => s.Key, StringComparer.OrdinalIgnoreCase);

    public async Task<Result<IReadOnlyList<OfferListItemResponse>>> ListForReportAsync(IReportOffersQuery query, CancellationToken ct)
    {
        var report = await reports.GetAsync(query.ReportId, ct);
        if (report is null)
            return Errors.Reports.NotFound;
        if (!report.IsOwnedBy(currentUser.UserId))
            return Errors.Reports.NotOwner;

        var list = await offers.ListForReportAsync(report.Id, Resolve(query.SortKey), ct);
        return Result.Success(list);
    }

    /// <summary>Anahtara uyan strateji; boş veya bilinmeyen anahtar için varsayılan (price).</summary>
    public IOfferSortStrategy Resolve(string? sortKey) =>
        sortKey is not null && _strategies.TryGetValue(sortKey.Trim(), out var strategy)
            ? strategy
            : _strategies[OfferSortKeys.Default];

    // UC-03 ana akış 5–8, alternatif akış 6a (eşleşme yok) ve 7a (ikinci teklif).
    public async Task<Result<OfferResponse>> SubmitAsync(ISubmitOfferRequest request, CancellationToken ct)
    {
        var mechanicId = currentUser.UserId;

        // Eşleşme kontrolü rapor yüklenmeden yapılır: eşleşmeyen usta raporun var olup olmadığını da öğrenemez.
        if (!await matches.IsMatchedAsync(request.ReportId, mechanicId, ct))
            return Errors.Offers.NotMatched;

        var report = await reports.GetWithOffersAsync(request.ReportId, ct);
        if (report is null)
            return Errors.Reports.NotFound;
        if (!report.CanReceiveOfferFrom(mechanicId))
            return Errors.Offers.ReportNotOpen;
        if (report.Offers.Any(o => o.MechanicId == mechanicId))
            return Errors.Offers.AlreadyExists; // frontend güncelleme moduna geçer

        var now = clock.UtcNow;
        Offer offer;
        try
        {
            var price = PriceChain.Build(request.PriceItems ?? []);
            offer = Offer.Create(report, mechanicId, price, request.EstimatedDays, request.Note, now);
        }
        catch (DomainException ex) when (IsPricingError(ex.Code))
        {
            return Error.Validation(ex.Code, ex.Message);
        }

        // Aynı anda gelen ikinci istek ix_offers_report_id_mechanic_id ile ConflictException alır → 409.
        await offers.AddAsync(offer, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return OfferResponse.From(offer);
    }

    public async Task<Result<OfferResponse>> UpdateAsync(IUpdateOfferRequest request, CancellationToken ct)
    {
        var offer = await offers.GetAsync(request.OfferId, ct);
        if (offer is null || offer.MechanicId != currentUser.UserId)
            return Errors.Offers.NotFound; // başka ustanın teklifinin varlığı da sızdırılmaz

        var report = await reports.GetAsync(offer.ReportId, ct);
        if (report is null)
            return Errors.Reports.NotFound;

        try
        {
            var price = PriceChain.Build(request.PriceItems ?? []);
            offer.UpdatePricing(report, price, request.EstimatedDays, request.Note, clock.UtcNow); // Pending + Open değilse 409
        }
        catch (DomainException ex) when (IsPricingError(ex.Code))
        {
            return Error.Validation(ex.Code, ex.Message);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return OfferResponse.From(offer);
    }

    public async Task<Result> WithdrawAsync(Guid offerId, CancellationToken ct)
    {
        var offer = await offers.GetAsync(offerId, ct);
        if (offer is null || offer.MechanicId != currentUser.UserId)
            return Errors.Offers.NotFound;

        var report = await reports.GetAsync(offer.ReportId, ct);
        if (report is null)
            return Errors.Reports.NotFound;

        offer.Withdraw(report, clock.UtcNow); // yalnızca Pending; değilse OFFER_INVALID_STATE → 409
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<OfferResponse?>> GetMyOfferForReportAsync(Guid reportId, CancellationToken ct)
    {
        var mechanicId = currentUser.UserId;
        var offer = await offers.GetByReportAndMechanicAsync(reportId, mechanicId, ct);
        if (offer is null && !await matches.IsMatchedAsync(reportId, mechanicId, ct))
            return Errors.Offers.NotMatched;

        return Result.Success<OfferResponse?>(offer is null ? null : OfferResponse.From(offer));
    }

    public async Task<Result<PagedResult<MyOfferListItemResponse>>> ListMineAsync(IMyOffersQuery query, CancellationToken ct)
    {
        var paging = new Paging(Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, MaxPageSize));
        return await offers.ListByMechanicAsync(currentUser.UserId, query.Status, paging, ct);
    }

    /// <summary>Fiyat ve süre kuralları istek hatasıdır (400); durum hataları (rapor/teklif durumu) 409 olarak kalır.</summary>
    private static bool IsPricingError(string code) =>
        code is ErrorCodes.OfferLaborRequired
            or ErrorCodes.OfferTotalInvalid
            or ErrorCodes.OfferEstimatedDaysInvalid
            or ErrorCodes.PriceAmountInvalid
            or ErrorCodes.ValidationFailed;

    private sealed record Paging(int Page, int PageSize) : IPagedQuery;
}
