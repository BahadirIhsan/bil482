using IndustryApp.Application.Accounts.Contracts;

namespace IndustryApp.Application.Abstractions.Repositories;

/// <summary>Panel özet kartlarının sayıları; her rol için tek gidişte okunur (SDD 12.1, N+1 yok).</summary>
public interface IDashboardReadRepository
{
    Task<CustomerDashboardCounts> GetCustomerCountsAsync(Guid customerId, CancellationToken ct);

    /// <summary>dayStart: bugünün başı (kabul edilen teklifler bu andan itibaren sayılır).</summary>
    Task<MechanicDashboardCounts> GetMechanicCountsAsync(Guid mechanicId, DateTimeOffset dayStart, CancellationToken ct);

    /// <summary>since: "son 24 saat" penceresinin başı; başarısız bildirim = Failed veya CircuitOpen teslim kaydı.</summary>
    Task<AdminDashboardCounts> GetAdminCountsAsync(DateTimeOffset since, CancellationToken ct);
}
