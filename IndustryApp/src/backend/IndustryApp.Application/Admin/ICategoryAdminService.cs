using IndustryApp.Application.Admin.Contracts;
using IndustryApp.Application.Common;

namespace IndustryApp.Application.Admin;

/// <summary>Hasar kategorisi yönetimi (YA-01, endpoint 40–41). Yalnızca admin çağırır.</summary>
public interface ICategoryAdminService
{
    /// <summary>Pasifler dahil tüm ağaç; admin ekranı pasif kategoriyi yeniden aktifleştirebilsin diye.</summary>
    Task<Result<IReadOnlyList<AdminCategoryNodeResponse>>> GetTreeAsync(CancellationToken ct);

    Task<Result<AdminCategoryNodeResponse>> CreateAsync(ICreateCategoryRequest request, CancellationToken ct);

    Task<Result> UpdateAsync(IUpdateCategoryRequest request, CancellationToken ct);

    Task<Result> SetActiveAsync(ISetCategoryActiveRequest request, CancellationToken ct);
}
