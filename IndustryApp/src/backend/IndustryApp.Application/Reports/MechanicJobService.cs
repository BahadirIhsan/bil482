using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Common;
using IndustryApp.Application.Offers.Contracts;
using IndustryApp.Application.Reports.Contracts;

namespace IndustryApp.Application.Reports;

/// <summary>
/// Ustanın iş ekranları (UC-03). Yetki eşleşmeye dayanır: usta yalnızca report_matches'te kaydı olan raporları görür;
/// eşleşmeyen usta raporun var olup olmadığını da öğrenemez (403 NOT_MATCHED). Kapalı teklif kuralı (K-06): liste ve
/// detay modellerinde yalnızca ustanın kendi teklifi vardır, başka ustaların teklifleri sorguya hiç girmez.
/// </summary>
public sealed class MechanicJobService(
    IAccidentReportRepository reports,
    IReportMatchRepository matches,
    IOfferRepository offers,
    IMechanicProfileRepository mechanics,
    IVehicleTypeRepository vehicleTypes,
    IDamageCategoryRepository damageCategories,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IDateTimeProvider clock) : IMechanicJobService
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<MechanicJobListItemResponse>>> ListAsync(IMechanicJobsQuery query, CancellationToken ct)
    {
        var paging = new Paging(Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, MaxPageSize));
        return await matches.ListJobsForMechanicAsync(currentUser.UserId, query.Filter, paging, ct);
    }

    public async Task<Result<MechanicJobDetailResponse>> GetAsync(Guid reportId, CancellationToken ct)
    {
        var mechanicId = currentUser.UserId;

        // Eşleşme kontrolü ve "görüldü" işareti tek adımda: eşleşme yoksa false döner (viewed_at yalnızca ilk açılışta yazılır).
        if (!await matches.MarkViewedAsync(reportId, mechanicId, clock.UtcNow, ct))
            return Errors.Offers.NotMatched;

        var report = await reports.GetWithDetailsAsync(reportId, ct);
        if (report is null)
            return Errors.Reports.NotFound;

        var myOffer = await offers.GetByReportAndMechanicAsync(report.Id, mechanicId, ct);

        var vehicleTypeName = (await vehicleTypes.ListActiveAsync(ct))
            .FirstOrDefault(v => v.Id == report.VehicleTypeId)?.Name ?? "-";
        var categoryIds = report.DamageItems.Select(d => d.DamageCategoryId).Distinct().ToList();
        var categoryNames = (await damageCategories.GetByIdsAsync(categoryIds, ct)).ToDictionary(c => c.Id, c => c.Name);

        await unitOfWork.SaveChangesAsync(ct);

        return new MechanicJobDetailResponse(
            report.Id,
            report.Status,
            report.City,
            report.District,
            report.Description,
            vehicleTypeName,
            report.CreatedAt,
            report.ExpiresAt,
            CanSubmitOffer: myOffer is null && report.CanReceiveOffers,
            report.DamageItems
                .Select(d => new ReportDamageItemResponse(
                    d.DamageCategoryId, categoryNames.GetValueOrDefault(d.DamageCategoryId, "-"), d.Severity, d.Note))
                .ToList(),
            report.Photos.OrderBy(p => p.SortOrder).Select(p => p.Id).ToList(),
            myOffer is null ? null : OfferResponse.From(myOffer));
    }

    public async Task<Result> SetAvailabilityAsync(ISetAvailabilityRequest request, CancellationToken ct)
    {
        var profile = await mechanics.GetAsync(currentUser.UserId, ct);
        if (profile is null)
            return Errors.Auth.MechanicNotApproved;

        profile.SetAvailability(request.IsAvailable, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    private sealed record Paging(int Page, int PageSize) : IPagedQuery;
}
