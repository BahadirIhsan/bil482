namespace IndustryApp.Application.Matching.Filters;

// [UC-03][PAT-03.3] Chain of Responsibility + Template Method
// Niyet:   Adaylar sırası ayarla değişebilen bağımsız kontrollerden geçer: onaylı ve aktif → uzmanlık → müsait → kapasite.
// Neden:   Tüm kontroller tek metotta olsaydı sıra değiştirmek veya kontrol eklemek mevcut kodu bozardı; hangi kontrolün
//          kaç adayı elediği de görünmezdi.
// Kazanım: ApplyAsync iskeleti sabittir (filtrele → izle → boşsa dur → devret); alt sınıf yalnızca FilterAsync yazar.
//          Yeni filtre = yeni sınıf + Matching:Filters listesine bir ad.
// Metrik:  Yeni filtre eklemek mevcut filtre testlerinden 0 tanesini bozar; TC-03.1.1 ile doğrulanır.
public abstract class MechanicFilterBase : IMechanicFilter
{
    private IMechanicFilter? _next;

    public abstract string Name { get; }

    public IMechanicFilter SetNext(IMechanicFilter? next)
    {
        _next = next;
        return next ?? this;
    }

    // Template Method: sıra sabit, adım alt sınıfta.
    public async Task<IReadOnlyList<MechanicCandidate>> ApplyAsync(
        IMatchingContext context, IReadOnlyList<MechanicCandidate> candidates, CancellationToken ct)
    {
        var remaining = candidates.Count == 0 ? candidates : await FilterAsync(context, candidates, ct);
        context.Trace(Name, candidates.Count, remaining.Count);
        return remaining.Count == 0 || _next is null ? remaining : await _next.ApplyAsync(context, remaining, ct);
    }

    protected abstract Task<IReadOnlyList<MechanicCandidate>> FilterAsync(
        IMatchingContext context, IReadOnlyList<MechanicCandidate> candidates, CancellationToken ct);

    protected static Task<IReadOnlyList<MechanicCandidate>> Keep(IEnumerable<MechanicCandidate> candidates) =>
        Task.FromResult<IReadOnlyList<MechanicCandidate>>(candidates.ToList());
}
