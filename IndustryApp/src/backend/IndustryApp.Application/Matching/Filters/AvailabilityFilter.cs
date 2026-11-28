namespace IndustryApp.Application.Matching.Filters;

/// <summary>[UC-03][PAT-03.3] Zincir halkası: müsaitlik anahtarı açık ustalar kalır (endpoint 10).</summary>
public sealed class AvailabilityFilter : MechanicFilterBase
{
    public const string FilterName = "Availability";

    public override string Name => FilterName;

    protected override Task<IReadOnlyList<MechanicCandidate>> FilterAsync(
        IMatchingContext context, IReadOnlyList<MechanicCandidate> candidates, CancellationToken ct) =>
        Keep(candidates.Where(c => c.IsAvailable));
}
