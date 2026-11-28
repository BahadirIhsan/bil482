namespace IndustryApp.Application.Matching;

/// <summary>
/// UC-03 otomatik eşleştirme (FR-03.1). Yalnızca AccidentReportCreatedMatchingHandler çağırır; rapor servisi
/// eşleştirmeyi bilmez (PAT-03.1).
/// </summary>
public interface IMatchingService
{
    /// <summary>
    /// Raporu yükler, stratejiyle adayları bulur, filtre zincirinden geçirir, en fazla Matching:MaxMechanicsPerReport
    /// ustayı report_matches'e yazar ve MechanicsMatchedEvent yayınlar. Aynı rapor için tekrar çağrılırsa mevcut
    /// eşleşmeler atlanır (idempotent).
    /// </summary>
    Task<MatchingResult> MatchAsync(Guid reportId, CancellationToken ct);
}

/// <summary>Eşleştirme turunun özeti; loglama ve testler için.</summary>
public sealed record MatchingResult(
    Guid ReportId,
    string? StrategyCode,
    int CandidateCount,
    IReadOnlyList<Guid> MatchedMechanicIds,
    IReadOnlyList<MatchingTraceEntry> Trace,
    bool Skipped = false)
{
    public static MatchingResult SkippedFor(Guid reportId) => new(reportId, null, 0, [], [], Skipped: true);
}
