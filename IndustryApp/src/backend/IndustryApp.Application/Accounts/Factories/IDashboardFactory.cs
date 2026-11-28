using IndustryApp.Application.Accounts.Contracts;

namespace IndustryApp.Application.Accounts.Factories;

// [UC-01][PAT-01.2] Abstract Factory
// Niyet:   Her rol için birbirine ait üç ürünü (menü, özet kartları, hızlı işlemler) tek bir fabrika ailesinden üretir.
// Neden:   Parçalar ayrı ayrı rol kontrolüyle kurulsaydı bir müşteriye usta menüsü veya admin kartı gitmesi bir if
//          hatasına bağlı kalırdı; yeni rol her metotta yeni dal demekti.
// Kazanım: AccountService rolün fabrikasını bir kez seçer ve üç parçayı aynı aileden alır; yanlış rol–panel kombinasyonu
//          yapısal olarak oluşamaz. Yeni rol = yeni fabrika sınıfı + DI kaydı.
// Metrik:  Yanlış rol–panel kombinasyonu sayısı 0; TC-01.4.1 (rollerin menü anahtarları kesişmez) ile doğrulanır.
public interface IDashboardFactory
{
    /// <summary>Fabrikanın ait olduğu rol (RoleNames).</summary>
    string Role { get; }

    IReadOnlyList<DashboardMenuItem> CreateMenu();

    Task<IReadOnlyList<DashboardSummaryCard>> CreateSummaryAsync(Guid userId, CancellationToken ct);

    IReadOnlyList<DashboardQuickAction> CreateQuickActions();
}
