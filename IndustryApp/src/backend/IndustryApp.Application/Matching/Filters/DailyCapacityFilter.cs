using IndustryApp.Application.Abstractions.Repositories;

namespace IndustryApp.Application.Matching.Filters;

/// <summary>
/// [UC-03][PAT-03.3] Zincir halkası: bugün kabul edilen teklif sayısı günlük kapasitesinin altında olan ustalar kalır.
/// Tüm adaylar için tek gruplu sorgu atılır (SDD 12.2); gün, turun başladığı anın UTC gününe göre hesaplanır.
/// </summary>
public sealed class DailyCapacityFilter(IMechanicProfileRepository mechanics) : MechanicFilterBase
{
    public const string FilterName = "DailyCapacity";

    public override string Name => FilterName;

    protected override async Task<IReadOnlyList<MechanicCandidate>> FilterAsync(
        IMatchingContext context, IReadOnlyList<MechanicCandidate> candidates, CancellationToken ct)
    {
        var dayStart = new DateTimeOffset(context.Now.UtcDateTime.Date, TimeSpan.Zero);
        var acceptedToday = await mechanics.CountAcceptedTodayAsync(candidates.Select(c => c.MechanicId).ToList(), dayStart, ct);
        return candidates.Where(c => acceptedToday.GetValueOrDefault(c.MechanicId) < c.DailyCapacity).ToList();
    }
}
