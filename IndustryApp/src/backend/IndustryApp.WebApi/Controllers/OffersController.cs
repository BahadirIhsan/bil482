using IndustryApp.Application.Common;
using IndustryApp.Application.Offers;
using IndustryApp.Application.Offers.Contracts;
using IndustryApp.Domain.Offers;
using IndustryApp.WebApi.Contracts;
using IndustryApp.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustryApp.WebApi.Controllers;

/// <summary>
/// Teklif uçları. Müşteri: raporun teklif listesi (UC-04, endpoint 27); sıralama anahtarı olduğu gibi servise geçer,
/// stratejiyi OfferService seçer (PAT-04.4). Usta: teklif verme, güncelleme, geri çekme, "Tekliflerim" ve rapordaki
/// kendi teklifi (UC-03, endpoint 23–26, 28). Hiçbir usta ucu başka bir ustanın teklifini döndürmez (K-06).
/// </summary>
public sealed class OffersController(IOfferService offers) : ApiControllerBase
{
    /// <summary>27 · Raporun teklifleri; sort = price | fastest | newest (tanımsızsa price).</summary>
    [HttpGet("api/reports/{reportId:guid}/offers")]
    [Authorize(Policy = AuthPolicies.CustomerOnly)]
    [ProducesResponseType<IReadOnlyList<OfferListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(Guid reportId, [FromQuery] string? sort, CancellationToken ct) =>
        ToActionResult(await offers.ListForReportAsync(new ReportOffersQuery(reportId, sort), ct));

    /// <summary>23 · Teklif ver. Eşleşme yoksa 403 NOT_MATCHED, ikinci teklifte 409 OFFER_ALREADY_EXISTS.</summary>
    [HttpPost("api/offers")]
    [Authorize(Policy = AuthPolicies.ApprovedMechanic)]
    [ProducesResponseType<OfferResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Submit([FromBody] SubmitOfferRequest request, CancellationToken ct) =>
        ToActionResult(await offers.SubmitAsync(request, ct), offer => StatusCode(StatusCodes.Status201Created, offer));

    /// <summary>24 · Bekleyen teklifi güncelle; kalemler silinip yeniden yazılır.</summary>
    [HttpPut("api/offers/{offerId:guid}")]
    [Authorize(Policy = AuthPolicies.ApprovedMechanic)]
    [ProducesResponseType<OfferResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid offerId, [FromBody] UpdateOfferRequest request, CancellationToken ct) =>
        ToActionResult(await offers.UpdateAsync(request with { OfferId = offerId }, ct));

    /// <summary>25 · Bekleyen teklifi geri çek.</summary>
    [HttpPost("api/offers/{offerId:guid}/withdraw")]
    [Authorize(Policy = AuthPolicies.ApprovedMechanic)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Withdraw(Guid offerId, CancellationToken ct) =>
        ToActionResult(await offers.WithdrawAsync(offerId, ct));

    /// <summary>26 · Ustanın teklifleri, en yeni önce; status = Pending | Accepted | NotSelected | Withdrawn | Closed.</summary>
    [HttpGet("api/offers/mine")]
    [Authorize(Policy = AuthPolicies.ApprovedMechanic)]
    [ProducesResponseType<PagedResult<MyOfferListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListMine(
        [FromQuery] OfferStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        ToActionResult(await offers.ListMineAsync(new MyOffersQuery(status, page, pageSize), ct));

    /// <summary>28 · Ustanın bu rapora verdiği teklif; teklif yoksa 204.</summary>
    [HttpGet("api/mechanic/jobs/{reportId:guid}/my-offer")]
    [Authorize(Policy = AuthPolicies.ApprovedMechanic)]
    [ProducesResponseType<OfferResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GetMine(Guid reportId, CancellationToken ct) =>
        ToActionResult(await offers.GetMyOfferForReportAsync(reportId, ct), offer => offer is null ? NoContent() : Ok(offer));

    private sealed record MyOffersQuery(OfferStatus? Status, int Page, int PageSize) : IMyOffersQuery;
}
