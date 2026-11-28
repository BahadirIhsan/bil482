namespace IndustryApp.Application.Matching.Filters;

/// <summary>
/// [UC-03][PAT-03.3] Zincir halkası: uzmanlıklarından en az biri raporun kök hasar kategorileriyle kesişen ustalar kalır.
/// Strateji sorgusu da uzmanlıkla daraltır; filtre, yeni bir stratejinin bu kuralı unutmasına karşı ikinci güvencedir.
/// </summary>
public sealed class SpecialtyFilter : MechanicFilterBase
{
    public const string FilterName = "Specialty";

    public override string Name => FilterName;

    protected override Task<IReadOnlyList<MechanicCandidate>> FilterAsync(
        IMatchingContext context, IReadOnlyList<MechanicCandidate> candidates, CancellationToken ct) =>
        Keep(candidates.Where(c => c.SpecialtyCategoryIds.Any(context.RootCategoryIds.Contains)));
}
