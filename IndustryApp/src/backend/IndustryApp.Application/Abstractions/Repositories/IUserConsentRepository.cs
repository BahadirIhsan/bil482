using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Domain.Accounts;

namespace IndustryApp.Application.Abstractions.Repositories;

public interface IUserConsentRepository
{
    Task AddRangeAsync(IEnumerable<UserConsent> consents, CancellationToken ct);

    /// <summary>Kullanıcının onay geçmişi (sözleşme kodu, başlık, sürüm, tarih), en yeniden eskiye.</summary>
    Task<IReadOnlyList<ConsentResponse>> ListByUserAsync(Guid userId, CancellationToken ct);
}
