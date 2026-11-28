using IndustryApp.Application.Admin;
using IndustryApp.Application.Admin.Contracts;
using IndustryApp.Application.Common;
using IndustryApp.Domain.Accounts;
using IndustryApp.WebApi.Contracts;
using IndustryApp.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustryApp.WebApi.Controllers;

/// <summary>Usta onayı (YA-01, endpoint 37–39). Yalnızca admin.</summary>
[Route("api/admin/mechanics")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminMechanicsController(IMechanicApprovalService approvals) : ApiControllerBase
{
    /// <summary>37 · Ustalar, en eski başvuru önce; status = PendingApproval | Approved | Rejected (boşsa hepsi).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<PendingMechanicResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] MechanicApprovalStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        ToActionResult(await approvals.ListAsync(new ApprovalQuery(status, page, pageSize), ct));

    /// <summary>38 · Onay; usta uygulama içi ve e-posta bildirimi alır. Onaylı ustada 409 MECHANIC_INVALID_STATUS.</summary>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct) =>
        ToActionResult(await approvals.ApproveAsync(id, ct));

    /// <summary>39 · Gerekçeli ret; yalnızca bekleyen usta reddedilebilir.</summary>
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectMechanicRequest request, CancellationToken ct) =>
        ToActionResult(await approvals.RejectAsync(request with { MechanicId = id }, ct));

    private sealed record ApprovalQuery(MechanicApprovalStatus? Status, int Page, int PageSize) : IMechanicApprovalQuery;
}
