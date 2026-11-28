using IndustryApp.Application.Common;
using IndustryApp.Application.Reports;
using IndustryApp.Application.Reports.Contracts;
using IndustryApp.WebApi.Contracts;
using IndustryApp.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustryApp.WebApi.Controllers;

/// <summary>
/// Ustanın iş uç noktaları (UC-03): eşleştiği raporların listesi ve detayı (21, 22) ve müsaitlik (10). Yalnızca onaylı
/// usta erişir; detay yalnızca eşleşmiş ustaya açıktır ve başka ustaların tekliflerini hiçbir zaman içermez (K-06).
/// </summary>
[Authorize(Policy = AuthPolicies.ApprovedMechanic)]
public sealed class MechanicJobsController(IMechanicJobService jobs) : ApiControllerBase
{
    /// <summary>21 · İş listesi; filter = New | Offered | Won | Lost (varsayılan New), en yeni eşleşme önce.</summary>
    [HttpGet("api/mechanic/jobs")]
    [ProducesResponseType<PagedResult<MechanicJobListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] MechanicJobFilter filter = MechanicJobFilter.New,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        ToActionResult(await jobs.ListAsync(new MechanicJobsQuery(filter, page, pageSize), ct));

    /// <summary>22 · İş detayı; ilk açılışta eşleşme "görüldü" olarak işaretlenir. Eşleşme yoksa 403 NOT_MATCHED.</summary>
    [HttpGet("api/mechanic/jobs/{reportId:guid}")]
    [ProducesResponseType<MechanicJobDetailResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid reportId, CancellationToken ct) =>
        ToActionResult(await jobs.GetAsync(reportId, ct));

    /// <summary>10 · Müsaitlik; müsait olmayan usta yeni eşleştirmelere girmez.</summary>
    [HttpPut("api/account/availability")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetAvailability([FromBody] SetAvailabilityRequest request, CancellationToken ct) =>
        ToActionResult(await jobs.SetAvailabilityAsync(request, ct));

    private sealed record MechanicJobsQuery(MechanicJobFilter Filter, int Page, int PageSize) : IMechanicJobsQuery;
}
