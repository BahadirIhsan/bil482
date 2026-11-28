using IndustryApp.Application.Admin;
using IndustryApp.Application.Admin.Contracts;
using IndustryApp.WebApi.Contracts;
using IndustryApp.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IndustryApp.WebApi.Controllers;

/// <summary>
/// Hasar kategorisi yönetimi (YA-01, endpoint 40–41). Yalnızca admin. Her değişiklik katalog önbelleğini temizler;
/// rapor sihirbazı (endpoint 11) değişikliği hemen görür.
/// </summary>
[Route("api/admin/damage-categories")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminCategoriesController(ICategoryAdminService categories) : ApiControllerBase
{
    /// <summary>40 · Pasifler dahil tüm ağaç (admin ekranı).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminCategoryNodeResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Tree(CancellationToken ct) =>
        ToActionResult(await categories.GetTreeAsync(ct));

    /// <summary>40 · Yeni kategori; 4. seviyede 400 CATEGORY_MAX_DEPTH, aynı kodda 409 UNIQUE_VIOLATION.</summary>
    [HttpPost]
    [ProducesResponseType<AdminCategoryNodeResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request, CancellationToken ct) =>
        ToActionResult(await categories.CreateAsync(request, ct), node => StatusCode(StatusCodes.Status201Created, node));

    /// <summary>41 · Ad ve sıra değişikliği.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryRequest request, CancellationToken ct) =>
        ToActionResult(await categories.UpdateAsync(request with { CategoryId = id }, ct));

    /// <summary>41 · Aktifleştirme / pasifleştirme; pasif kategori yeni raporlarda görünmez, mevcut raporlar etkilenmez.</summary>
    [HttpPost("{id:int}/active")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetActive(int id, [FromBody] SetCategoryActiveRequest request, CancellationToken ct) =>
        ToActionResult(await categories.SetActiveAsync(request with { CategoryId = id }, ct));
}
