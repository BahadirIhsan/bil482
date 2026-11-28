using IndustryApp.Application.Common;
using IndustryApp.Domain.Accounts;

namespace IndustryApp.Application.Admin.Contracts;

/// <summary>Admin usta onay listesi sorgusu (endpoint 37); Status null ise tüm durumlar.</summary>
public interface IMechanicApprovalQuery : IPagedQuery
{
    MechanicApprovalStatus? Status { get; }
}

/// <summary>Usta reddi (endpoint 39). Gerekçe zorunludur; usta bunu durum ekranında görür.</summary>
public interface IRejectMechanicRequest
{
    Guid MechanicId { get; }

    string Reason { get; }
}

/// <summary>Yeni hasar kategorisi (endpoint 40). ParentId null ise 1. seviye (kök) kategori açılır.</summary>
public interface ICreateCategoryRequest
{
    int? ParentId { get; }

    string Code { get; }

    string Name { get; }

    short SortOrder { get; }
}

/// <summary>Kategori adı ve sırası (endpoint 41, PUT). Kod değişmez; raporlar ve uzmanlıklar koda değil kimliğe bağlıdır.</summary>
public interface IUpdateCategoryRequest
{
    int CategoryId { get; }

    string Name { get; }

    short SortOrder { get; }
}

/// <summary>Kategoriyi aktifleştirme / pasifleştirme (endpoint 41, POST .../active).</summary>
public interface ISetCategoryActiveRequest
{
    int CategoryId { get; }

    bool IsActive { get; }
}

/// <summary>Admin kategori ağacındaki düğüm; pasif kategoriler de görünür (Composite, PAT-02.2).</summary>
public sealed record AdminCategoryNodeResponse(
    int Id,
    int? ParentId,
    string Code,
    string Name,
    short Level,
    short SortOrder,
    bool IsActive,
    IReadOnlyList<AdminCategoryNodeResponse> Children);
