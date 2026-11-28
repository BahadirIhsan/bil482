using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace IndustryApp.Application.Matching.Strategies;

// [UC-03][PAT-03.2] Strategy (eşleştirme) · somut strateji: RADIUS
// Niyet:   Raporun konumuna Matching:DefaultRadiusKm (varsayılan 15 km) içindeki ustaları en yakından uzağa bulur.
// Neden:   İl sınırına yakın kazalarda komşu ildeki yakın atölye şehir stratejisinde hiç görünmez.
// Kazanım: Haversine SQL ile PostGIS gerekmeden mesafe; mesafe report_matches.distance_km'ye yazılır.
// Metrik:  TC-03.1.2 (Matching:Strategy = RADIUS iken bu sınıf seçilir).
public sealed class RadiusMatchingStrategy(IMechanicProfileRepository mechanics, IOptions<MatchingOptions> options) : IMatchingStrategy
{
    public const string StrategyCode = "RADIUS";

    public string Code => StrategyCode;

    public Task<IReadOnlyList<MechanicCandidate>> FindCandidatesAsync(IMatchingContext context, CancellationToken ct) =>
        mechanics.FindCandidatesWithinRadiusAsync(
            context.Latitude, context.Longitude, options.Value.DefaultRadiusKm, context.RootCategoryIds, ct);
}
