using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Domain.Accounts;

namespace IndustryApp.Application.Accounts.Factories;

/// <summary>[UC-01][PAT-01.2] Abstract Factory · müşteri ailesi: raporlar, yeni rapor, bildirimler, profil.</summary>
public sealed class CustomerDashboardFactory(IDashboardReadRepository counts) : IDashboardFactory
{
    public string Role => RoleNames.Customer;

    public IReadOnlyList<DashboardMenuItem> CreateMenu() =>
    [
        new("customer.home", "Panelim"),
        new("customer.reports", "Raporlarım"),
        new("customer.newReport", "Yeni rapor"),
        new("customer.notifications", "Bildirimler"),
        new("customer.profile", "Profil")
    ];

    public async Task<IReadOnlyList<DashboardSummaryCard>> CreateSummaryAsync(Guid userId, CancellationToken ct)
    {
        var c = await counts.GetCustomerCountsAsync(userId, ct);
        return
        [
            new("customer.openReports", "Açık rapor", c.OpenReports),
            new("customer.pendingOffers", "Bekleyen teklif", c.PendingOffers),
            new("customer.completedJobs", "Tamamlanan iş", c.CompletedJobs)
        ];
    }

    public IReadOnlyList<DashboardQuickAction> CreateQuickActions() => [new("customer.createReport", "Hasar bildir")];
}
