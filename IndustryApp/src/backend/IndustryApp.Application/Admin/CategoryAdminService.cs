using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Admin.Contracts;
using IndustryApp.Application.Catalog;
using IndustryApp.Application.Common;
using IndustryApp.Domain.Catalog;
using IndustryApp.Domain.Common;
using Microsoft.Extensions.Caching.Memory;

namespace IndustryApp.Application.Admin;

/// <summary>
/// Hasar kategorisi yönetimi (YA-01). Ağaç kuralları DamageCategory'dedir (Composite, PAT-02.2): en fazla 3 seviye,
/// pasif kategorinin altına ekleme yok. Pasifleştirme silme değildir: kategori yeni raporlarda görünmez, mevcut raporlar
/// ve uzmanlıklar etkilenmez. Her değişiklikten sonra katalog önbelleği (endpoint 11, 10 dk) temizlenir; aksi halde
/// değişiklik rapor sihirbazında önbellek süresi dolana kadar görünmezdi.
/// </summary>
public sealed class CategoryAdminService(
    IDamageCategoryRepository categories,
    IUnitOfWork unitOfWork,
    IMemoryCache cache) : ICategoryAdminService
{
    public async Task<Result<IReadOnlyList<AdminCategoryNodeResponse>>> GetTreeAsync(CancellationToken ct)
    {
        var roots = await categories.GetTreeAsync(includeInactive: true, ct);
        return roots.Select(ToNode).ToList();
    }

    public async Task<Result<AdminCategoryNodeResponse>> CreateAsync(ICreateCategoryRequest request, CancellationToken ct)
    {
        DamageCategory? parent = null;
        if (request.ParentId is { } parentId)
        {
            parent = await categories.GetAsync(parentId, ct);
            if (parent is null)
                return Errors.Admin.CategoryNotFound;
        }

        DamageCategory category;
        try
        {
            category = DamageCategory.Create(request.Code, request.Name, request.SortOrder, parent);
        }
        catch (DomainException ex)
        {
            // CATEGORY_MAX_DEPTH (4. seviye) ve CATEGORY_INACTIVE (pasif üst kategori): istek hatasıdır (400).
            return Error.Validation(ex.Code, ex.Message);
        }

        // Aynı kod ikinci kez gelirse ix_damage_categories_code → ConflictException → 409 UNIQUE_VIOLATION.
        await categories.AddAsync(category, ct);
        await unitOfWork.SaveChangesAsync(ct);
        InvalidateCatalog();

        return ToNode(category);
    }

    public async Task<Result> UpdateAsync(IUpdateCategoryRequest request, CancellationToken ct)
    {
        var category = await categories.GetAsync(request.CategoryId, ct);
        if (category is null)
            return Errors.Admin.CategoryNotFound;

        category.Rename(request.Name);
        category.ChangeSortOrder(request.SortOrder);
        await unitOfWork.SaveChangesAsync(ct);
        InvalidateCatalog();
        return Result.Success();
    }

    public async Task<Result> SetActiveAsync(ISetCategoryActiveRequest request, CancellationToken ct)
    {
        var category = await categories.GetAsync(request.CategoryId, ct);
        if (category is null)
            return Errors.Admin.CategoryNotFound;

        if (request.IsActive)
            category.Activate();
        else
            category.Deactivate();

        await unitOfWork.SaveChangesAsync(ct);
        InvalidateCatalog();
        return Result.Success();
    }

    private void InvalidateCatalog() => cache.Remove(CatalogCacheKeys.DamageTree);

    // Composite (PAT-02.2): dal ve yaprak aynı şekilde dolaşılır; admin pasif düğümleri de görür.
    private static AdminCategoryNodeResponse ToNode(DamageCategory category) =>
        new(category.Id, category.ParentId, category.Code, category.Name, category.Level, category.SortOrder, category.IsActive,
            category.SubCategories.OrderBy(c => c.SortOrder).ThenBy(c => c.Name).Select(ToNode).ToList());
}
