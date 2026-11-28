using IndustryApp.Domain.Accounts;

namespace IndustryApp.Application.Matching.Filters;

/// <summary>[UC-03][PAT-03.3] Zincir halkası: admin onaylı (FR-01.3) ve hesabı pasifleştirilmemiş ustalar kalır.</summary>
public sealed class ApprovedAndActiveFilter : MechanicFilterBase
{
    public const string FilterName = "ApprovedAndActive";

    public override string Name => FilterName;

    protected override Task<IReadOnlyList<MechanicCandidate>> FilterAsync(
        IMatchingContext context, IReadOnlyList<MechanicCandidate> candidates, CancellationToken ct) =>
        Keep(candidates.Where(c => c.ApprovalStatus == MechanicApprovalStatus.Approved && c.IsUserActive));
}
