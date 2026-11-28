using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Domain.Accounts;
using Microsoft.EntityFrameworkCore;

namespace IndustryApp.Infrastructure.Persistence.Repositories;

public sealed class UserConsentRepository(AppDbContext db) : IUserConsentRepository
{
    public Task AddRangeAsync(IEnumerable<UserConsent> consents, CancellationToken ct) =>
        db.UserConsents.AddRangeAsync(consents, ct);

    public async Task<IReadOnlyList<ConsentResponse>> ListByUserAsync(Guid userId, CancellationToken ct) =>
        await (
            from c in db.UserConsents.AsNoTracking()
            join d in db.LegalDocuments on c.LegalDocumentId equals d.Id
            where c.UserId == userId
            orderby c.AcceptedAt descending, d.Code
            select new ConsentResponse(d.Code, d.Title, d.Version, c.AcceptedAt))
            .ToListAsync(ct);
}
