namespace IndustryApp.Application.Matching.Strategies;

// [UC-03][PAT-03.2] Strategy (eşleştirme)
// Niyet:   Aday ustaların nasıl bulunacağını (şehir, yarıçap) değiştirilebilir bir politika olarak ayırır.
// Neden:   Politika MatchingService içinde if/switch olsaydı her yeni yöntem servisi değiştirirdi.
// Kazanım: Matching:Strategy ayarı kod dağıtmadan politikayı değiştirir; yeni yöntem = yeni sınıf + DI kaydı.
// Metrik:  Yeni strateji eklemek mevcut sınıflarda 0 değişiklik gerektirir; TC-03.1.2 ile doğrulanır.
public interface IMatchingStrategy
{
    /// <summary>Matching:Strategy ayarındaki kod (CITY, RADIUS).</summary>
    string Code { get; }

    /// <summary>Konum ve uzmanlıkla daraltılmış aday listesi; onay, müsaitlik ve kapasite kontrolünü filtre zinciri yapar.</summary>
    Task<IReadOnlyList<MechanicCandidate>> FindCandidatesAsync(IMatchingContext context, CancellationToken ct);
}
