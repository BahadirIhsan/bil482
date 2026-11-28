using IndustryApp.Application.Admin.Contracts;

namespace IndustryApp.WebApi.Contracts;

/// <summary>POST /api/admin/mechanics/{id}/reject gövdesi (endpoint 39). MechanicId route'tan atanır.</summary>
public sealed record RejectMechanicRequest(string Reason) : IRejectMechanicRequest
{
    public Guid MechanicId { get; init; }
}

/// <summary>POST /api/admin/damage-categories gövdesi (endpoint 40).</summary>
public sealed record CreateCategoryRequest(int? ParentId, string Code, string Name, short SortOrder) : ICreateCategoryRequest;

/// <summary>PUT /api/admin/damage-categories/{id} gövdesi (endpoint 41). CategoryId route'tan atanır.</summary>
public sealed record UpdateCategoryRequest(string Name, short SortOrder) : IUpdateCategoryRequest
{
    public int CategoryId { get; init; }
}

/// <summary>POST /api/admin/damage-categories/{id}/active gövdesi (endpoint 41). CategoryId route'tan atanır.</summary>
public sealed record SetCategoryActiveRequest(bool IsActive) : ISetCategoryActiveRequest
{
    public int CategoryId { get; init; }
}
