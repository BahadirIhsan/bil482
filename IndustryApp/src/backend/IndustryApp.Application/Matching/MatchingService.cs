using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Common.Options;
using IndustryApp.Application.Matching.Filters;
using IndustryApp.Application.Matching.Strategies;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IndustryApp.Application.Matching;

/// <summary>
/// UC-03 eşleştirme akışı (FR-03.1): rapor → strateji (PAT-03.2) → filtre zinciri (PAT-03.3) → en fazla
/// MaxMechanicsPerReport usta → report_matches → MechanicsMatchedEvent (PAT-03.1). Bildirim göndermez; olayı dinleyen
/// MechanicsMatchedNotificationHandler gönderir. Olay commit sonrasında kuyruğa girer.
/// </summary>
public sealed class MatchingService(
    IAccidentReportRepository reports,
    IDamageCategoryRepository categories,
    IReportMatchRepository matches,
    IMatchingStrategyResolver strategies,
    IMechanicFilterChainBuilder chainBuilder,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    IOptions<MatchingOptions> options,
    ILogger<MatchingService> log) : IMatchingService
{
    public async Task<MatchingResult> MatchAsync(Guid reportId, CancellationToken ct)
    {
        var report = await reports.GetWithDetailsAsync(reportId, ct);
        if (report is null || !report.CanReceiveOffers)
        {
            log.LogInformation("Rapor {ReportId} eşleştirilmedi: rapor yok veya artık Open değil", reportId);
            return MatchingResult.SkippedFor(reportId);
        }

        var categoryIds = report.DamageItems.Select(d => d.DamageCategoryId).Distinct().ToList();
        var rootIds = (await categories.GetByIdsAsync(categoryIds, ct)).Select(c => c.EffectiveRootId).Distinct().ToList();

        var context = new MatchingContext(report.Id, report.City, report.Latitude, report.Longitude, rootIds, clock.UtcNow);
        var strategy = strategies.Resolve();
        var candidates = await strategy.FindCandidatesAsync(context, ct);

        var chain = chainBuilder.Build();
        var survivors = chain is null ? candidates : await chain.ApplyAsync(context, candidates, ct);

        // Mesafe biliniyorsa en yakınlar önce (RADIUS sorgusu zaten sıralı); sınır ayardan gelir (A-4).
        var selected = survivors
            .OrderBy(c => c.DistanceKm ?? double.MaxValue)
            .Take(options.Value.MaxMechanicsPerReport)
            .Select(c => (c.MechanicId, c.DistanceKm is { } km ? (decimal?)Math.Round((decimal)km, 2) : null))
            .ToList();

        var added = report.RecordMatches(strategy.Code, selected, context.Now);
        await matches.AddRangeAsync(added, ct);
        await unitOfWork.SaveChangesAsync(ct);

        // "12 aday → 4 usta; 5'i Specialty, 3'ü DailyCapacity filtresinde elendi" (SDD 13.2).
        var removed = string.Join(", ", context.TraceEntries.Where(t => t.Removed > 0).Select(t => $"{t.Removed}'i {t.Filter}"));
        log.LogInformation(
            "Rapor {ReportId} eşleştirildi ({Strategy}): {CandidateCount} aday → {MatchedCount} usta; elenen: {Removed}",
            report.Id, strategy.Code, candidates.Count, added.Count, removed.Length == 0 ? "-" : removed);

        return new MatchingResult(report.Id, strategy.Code, candidates.Count, added.Select(m => m.MechanicId).ToList(), context.TraceEntries);
    }
}
