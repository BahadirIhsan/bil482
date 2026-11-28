namespace IndustryApp.Application.Accounts.Contracts;

/// <summary>
/// GET /api/account/dashboard (endpoint 7). Menü, özet kartları ve hızlı işlemler aynı fabrika ailesinden gelir
/// (PAT-01.2). Frontend her Key'i menuRegistry.ts ile ikon ve route'a eşler; bilinmeyen anahtar gösterilmez.
/// </summary>
public sealed record DashboardResponse(
    string Role,
    IReadOnlyList<DashboardMenuItem> Menu,
    IReadOnlyList<DashboardSummaryCard> Summary,
    IReadOnlyList<DashboardQuickAction> QuickActions);

/// <summary>Menü öğesi; Key rol önekiyle başlar (customer.*, mechanic.*, admin.*).</summary>
public sealed record DashboardMenuItem(string Key, string Label);

/// <summary>Özet kartı: sayı ve isteğe bağlı üst sınır (ör. bugün kabul edilen / günlük kapasite).</summary>
public sealed record DashboardSummaryCard(string Key, string Label, int Value, int? Max = null);

public sealed record DashboardQuickAction(string Key, string Label);

/// <summary>Müşteri özeti için okunan sayılar.</summary>
public sealed record CustomerDashboardCounts(int OpenReports, int PendingOffers, int CompletedJobs);

/// <summary>Usta özeti için okunan sayılar.</summary>
public sealed record MechanicDashboardCounts(int NewJobs, int PendingOffers, int AcceptedToday, int DailyCapacity, bool IsAvailable);

/// <summary>Yönetici özeti için okunan sayılar.</summary>
public sealed record AdminDashboardCounts(int PendingMechanics, int ReportsLast24Hours, int FailedDeliveries);
