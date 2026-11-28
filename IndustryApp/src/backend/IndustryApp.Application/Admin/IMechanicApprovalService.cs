using IndustryApp.Application.Admin.Contracts;
using IndustryApp.Application.Common;

namespace IndustryApp.Application.Admin;

/// <summary>Usta onayı (YA-01, endpoint 37–39). Yalnızca admin çağırır.</summary>
public interface IMechanicApprovalService
{
    Task<Result<PagedResult<PendingMechanicResponse>>> ListAsync(IMechanicApprovalQuery query, CancellationToken ct);

    Task<Result> ApproveAsync(Guid mechanicId, CancellationToken ct);

    Task<Result> RejectAsync(IRejectMechanicRequest request, CancellationToken ct);
}
