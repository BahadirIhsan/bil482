using IndustryApp.Application.Abstractions.Repositories;

namespace IndustryApp.Application.Matching.Strategies;

// [UC-03][PAT-03.2] Strategy (eşleştirme) · somut strateji: CITY
// Niyet:   Raporla aynı ildeki ve uzmanlığı raporun kök kategorilerinden biriyle kesişen ustaları bulur.
// Neden:   Varsayılan politika; konumu kesin olmayan raporlarda da (il/ilçe seçimi) çalışır.
// Kazanım: ix_mechanic_profiles_matching indeksiyle tek sorgu; filtreler yalnızca kısa listeyle çalışır.
// Metrik:  TC-03.1.2 (Matching:Strategy = CITY iken bu sınıf seçilir).
public sealed class CityMatchingStrategy(IMechanicProfileRepository mechanics) : IMatchingStrategy
{
    public const string StrategyCode = "CITY";

    public string Code => StrategyCode;

    public Task<IReadOnlyList<MechanicCandidate>> FindCandidatesAsync(IMatchingContext context, CancellationToken ct) =>
        mechanics.FindCandidatesByCityAsync(context.City, context.RootCategoryIds, ct);
}
