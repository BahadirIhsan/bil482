using IndustryApp.Application.Accounts;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.WebApi.Contracts;
using IndustryApp.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustryApp.WebApi.Controllers;

/// <summary>
/// Oturumdaki kullanıcının hesabı (UC-01): me (6), rol paneli (7, Abstract Factory PAT-01.2) ve profil düzenleme (8, 9).
/// Müsaitlik (10) MechanicJobsController'dadır.
/// </summary>
[Route("api/account")]
[Authorize]
public sealed class AccountController(IAccountService accounts) : ApiControllerBase
{
    /// <summary>6 · Ad, e-posta, telefon, roller, usta onay durumu, rolün profil alanları ve sözleşme onay geçmişi.</summary>
    [HttpGet("me")]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken ct) =>
        ToActionResult(await accounts.GetMeAsync(ct));

    /// <summary>7 · Rolün menüsü, özet kartları ve hızlı işlemleri; üçü de aynı fabrika ailesinden gelir.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType<DashboardResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard(CancellationToken ct) =>
        ToActionResult(await accounts.GetDashboardAsync(ct));

    /// <summary>8 · Müşteri profili: ad, telefon, il, ilçe.</summary>
    [HttpPut("customer-profile")]
    [Authorize(Policy = AuthPolicies.CustomerOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateCustomerProfile([FromBody] UpdateCustomerProfileRequest request, CancellationToken ct) =>
        ToActionResult(await accounts.UpdateCustomerProfileAsync(request, ct));

    /// <summary>9 · Usta profili: ad, telefon, atölye, adres, konum, uzmanlıklar, günlük kapasite. Onay beklerken de düzenlenebilir.</summary>
    [HttpPut("mechanic-profile")]
    [Authorize(Policy = AuthPolicies.MechanicAny)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateMechanicProfile([FromBody] UpdateMechanicProfileRequest request, CancellationToken ct) =>
        ToActionResult(await accounts.UpdateMechanicProfileAsync(request, ct));
}
