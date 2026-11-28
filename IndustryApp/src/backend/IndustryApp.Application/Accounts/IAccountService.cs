using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Application.Common;

namespace IndustryApp.Application.Accounts;

/// <summary>
/// Oturumdaki kullanıcının hesabı: me (6), rol paneli (7, Abstract Factory PAT-01.2), müşteri ve usta profili (8, 9).
/// Müsaitlik (10) ustanın iş akışına ait olduğu için IMechanicJobService'tedir.
/// </summary>
public interface IAccountService
{
    Task<Result<MeResponse>> GetMeAsync(CancellationToken ct);

    Task<Result<DashboardResponse>> GetDashboardAsync(CancellationToken ct);

    Task<Result> UpdateCustomerProfileAsync(IUpdateCustomerProfileRequest request, CancellationToken ct);

    Task<Result> UpdateMechanicProfileAsync(IUpdateMechanicProfileRequest request, CancellationToken ct);
}
