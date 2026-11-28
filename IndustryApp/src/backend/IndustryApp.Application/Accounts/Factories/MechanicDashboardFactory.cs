using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Domain.Accounts;

namespace IndustryApp.Application.Accounts.Factories;

/// <summary>
/// [UC-01][PAT-01.2] Abstract Factory · usta ailesi: işler, teklifler, bildirimler, profil; özet kartlarında yeni iş,
/// bekleyen teklif ve bugün kabul edilen / günlük kapasite. Gün, eşleştirmedeki kapasite filtresiyle aynı (UTC günü).
/// </summary>
public sealed class MechanicDashboardFactory(IDashboardReadRepository counts, IDateTimeProvider clock) : IDashboardFactory
{
    public string Role => RoleNames.Mechanic;

    public IReadOnlyList<DashboardMenuItem> CreateMenu() =>
    [
        new("mechanic.home", "Panelim"),
        new("mechanic.jobs", "İşler"),
        new("mechanic.offers", "Tekliflerim"),
        new("mechanic.notifications", "Bildirimler"),
        new("mechanic.profile", "Profil")
    ];

    public async Task<IReadOnlyList<DashboardSummaryCard>> CreateSummaryAsync(Guid userId, CancellationToken ct)
    {
        var dayStart = new DateTimeOffset(clock.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        var c = await counts.GetMechanicCountsAsync(userId, dayStart, ct);
        return
        [
            new("mechanic.newJobs", "Yeni iş", c.NewJobs),
            new("mechanic.pendingOffers", "Bekleyen teklif", c.PendingOffers),
            new("mechanic.acceptedToday", "Bugün kabul edilen", c.AcceptedToday, c.DailyCapacity),
            new("mechanic.available", "Müsait", c.IsAvailable ? 1 : 0, 1)
        ];
    }

    public IReadOnlyList<DashboardQuickAction> CreateQuickActions() => [new("mechanic.toggleAvailability", "Müsaitliği değiştir")];
}
