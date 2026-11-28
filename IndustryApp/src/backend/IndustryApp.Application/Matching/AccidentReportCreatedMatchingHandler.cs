using IndustryApp.Application.Abstractions;
using IndustryApp.Domain.Events;

namespace IndustryApp.Application.Matching;

/// <summary>
/// UC-02 → UC-03 köprüsü (PAT-03.1): rapor commit edildikten sonra kuyruktan gelen AccidentReportCreatedEvent ile
/// eşleştirmeyi başlatır. Müşterinin rapor oluşturma isteği bu işi beklemez (NFR-P2, TC-02.3.2).
/// </summary>
public sealed class AccidentReportCreatedMatchingHandler(IMatchingService matching) : IEventHandler<AccidentReportCreatedEvent>
{
    public Task HandleAsync(AccidentReportCreatedEvent e, CancellationToken ct) => matching.MatchAsync(e.ReportId, ct);
}
