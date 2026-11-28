using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Domain.Accounts;

namespace IndustryApp.Application.Accounts.Factories;

/// <summary>
/// [UC-01][PAT-01.2] Abstract Factory · yönetici ailesi: usta onayları ve kategoriler; özet kartlarında onay bekleyen
/// usta, son 24 saatte açılan rapor ve başarısız bildirim (Failed + CircuitOpen; Circuit Breaker'ın etkisi burada görünür).
/// </summary>
public sealed class AdminDashboardFactory(IDashboardReadRepository counts, IDateTimeProvider clock) : IDashboardFactory
{
    public string Role => RoleNames.Admin;

    public IReadOnlyList<DashboardMenuItem> CreateMenu() =>
    [
        new("admin.home", "Panel"),
        new("admin.mechanics", "Usta onayları"),
        new("admin.categories", "Kategoriler"),
        new("admin.notifications", "Bildirimler"),
        new("admin.profile", "Profil")
    ];

    public async Task<IReadOnlyList<DashboardSummaryCard>> CreateSummaryAsync(Guid userId, CancellationToken ct)
    {
        var c = await counts.GetAdminCountsAsync(clock.UtcNow.AddHours(-24), ct);
        return
        [
            new("admin.pendingMechanics", "Onay bekleyen usta", c.PendingMechanics),
            new("admin.reportsLast24h", "Son 24 saatte açılan rapor", c.ReportsLast24Hours),
            new("admin.failedDeliveries", "Başarısız bildirim (24 saat)", c.FailedDeliveries)
        ];
    }

    public IReadOnlyList<DashboardQuickAction> CreateQuickActions() => [new("admin.reviewPending", "Bekleyenleri incele")];
}
