using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Admin.Contracts;
using IndustryApp.Application.Common;

namespace IndustryApp.Application.Admin;

/// <summary>
/// Usta onay akışı (YA-01). Durum kuralları MechanicProfile'dadır (bekleyen veya reddedilmiş usta onaylanır, yalnızca
/// bekleyen usta reddedilir; aksi halde MECHANIC_INVALID_STATUS → 409). Usta, commit sonrası MechanicApproved /
/// MechanicRejected olaylarıyla uygulama içi ve e-posta bildirimi alır (PAT-03.1); servis bildirim kodunu bilmez.
/// Onaylanan ustanın elindeki token bir sonraki refresh'te güncellenir; frontend MECHANIC_APPROVED gelince hemen yeniler.
/// </summary>
public sealed class MechanicApprovalService(
    IMechanicProfileRepository mechanics,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IDateTimeProvider clock) : IMechanicApprovalService
{
    private const int MaxPageSize = 100;

    public async Task<Result<PagedResult<PendingMechanicResponse>>> ListAsync(IMechanicApprovalQuery query, CancellationToken ct)
    {
        var paging = new Paging(Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, MaxPageSize));
        return await mechanics.ListByApprovalStatusAsync(query.Status, paging, ct);
    }

    public async Task<Result> ApproveAsync(Guid mechanicId, CancellationToken ct)
    {
        var profile = await mechanics.GetAsync(mechanicId, ct);
        if (profile is null)
            return Errors.Admin.MechanicNotFound;

        profile.Approve(currentUser.UserId, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> RejectAsync(IRejectMechanicRequest request, CancellationToken ct)
    {
        var profile = await mechanics.GetAsync(request.MechanicId, ct);
        if (profile is null)
            return Errors.Admin.MechanicNotFound;

        profile.Reject(request.Reason, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    private sealed record Paging(int Page, int PageSize) : IPagedQuery;
}
