using IndustryApp.Application.Common;
using IndustryApp.Application.Reports.Contracts;

namespace IndustryApp.Application.Reports;

/// <summary>
/// Ustanın iş ekranları (UC-03): eşleştiği raporların listesi ve detayı (endpoint 21, 22) ve müsaitlik (endpoint 10).
/// </summary>
public interface IMechanicJobService
{
    Task<Result<PagedResult<MechanicJobListItemResponse>>> ListAsync(IMechanicJobsQuery query, CancellationToken ct);

    Task<Result<MechanicJobDetailResponse>> GetAsync(Guid reportId, CancellationToken ct);

    Task<Result> SetAvailabilityAsync(ISetAvailabilityRequest request, CancellationToken ct);
}
