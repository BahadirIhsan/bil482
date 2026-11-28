using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Domain.Accounts;
using IndustryApp.Domain.Notifications;
using IndustryApp.Domain.Offers;
using IndustryApp.Domain.Reports;
using Microsoft.EntityFrameworkCore;

namespace IndustryApp.Infrastructure.Persistence.Repositories;

/// <summary>Panel özetleri (PAT-01.2 fabrikalarının veri kaynağı). Yalnızca sayım sorguları; izlenen entity yok.</summary>
public sealed class DashboardReadRepository(AppDbContext db) : IDashboardReadRepository
{
    public async Task<CustomerDashboardCounts> GetCustomerCountsAsync(Guid customerId, CancellationToken ct)
    {
        var reports = db.AccidentReports.AsNoTracking().Where(r => r.CustomerId == customerId);
        var open = await reports.CountAsync(r => r.Status == ReportStatus.Open || r.Status == ReportStatus.OfferSelected, ct);
        var completed = await reports.CountAsync(r => r.Status == ReportStatus.Completed, ct);
        var pendingOffers = await db.Offers.AsNoTracking()
            .CountAsync(o => o.Status == OfferStatus.Pending
                             && db.AccidentReports.Any(r => r.Id == o.ReportId && r.CustomerId == customerId && r.Status == ReportStatus.Open), ct);
        return new CustomerDashboardCounts(open, pendingOffers, completed);
    }

    public async Task<MechanicDashboardCounts> GetMechanicCountsAsync(Guid mechanicId, DateTimeOffset dayStart, CancellationToken ct)
    {
        var profile = await db.MechanicProfiles.AsNoTracking()
            .Where(m => m.Id == mechanicId)
            .Select(m => new { m.DailyCapacity, m.IsAvailable })
            .FirstOrDefaultAsync(ct);

        // "Yeni iş" = iş listesindeki New sekmesiyle aynı kural: teklif verilmemiş Open eşleşmeler.
        var newJobs = await (
            from m in db.ReportMatches.AsNoTracking()
            join r in db.AccidentReports on m.ReportId equals r.Id
            where m.MechanicId == mechanicId
                  && r.Status == ReportStatus.Open
                  && !db.Offers.Any(o => o.ReportId == m.ReportId && o.MechanicId == mechanicId)
            select m).CountAsync(ct);

        var offers = db.Offers.AsNoTracking().Where(o => o.MechanicId == mechanicId);
        var pending = await offers.CountAsync(o => o.Status == OfferStatus.Pending, ct);
        var dayEnd = dayStart.AddDays(1);
        var acceptedToday = await offers.CountAsync(o => o.Status == OfferStatus.Accepted && o.DecidedAt >= dayStart && o.DecidedAt < dayEnd, ct);

        return new MechanicDashboardCounts(
            newJobs, pending, acceptedToday, profile?.DailyCapacity ?? MechanicProfile.DefaultDailyCapacity, profile?.IsAvailable ?? false);
    }

    public async Task<AdminDashboardCounts> GetAdminCountsAsync(DateTimeOffset since, CancellationToken ct)
    {
        var pending = await db.MechanicProfiles.AsNoTracking().CountAsync(m => m.ApprovalStatus == MechanicApprovalStatus.PendingApproval, ct);
        var reports = await db.AccidentReports.AsNoTracking().CountAsync(r => r.CreatedAt >= since, ct);
        var failed = await db.NotificationDeliveries.AsNoTracking()
            .CountAsync(d => d.CreatedAt >= since
                             && (d.Status == NotificationDeliveryStatus.Failed || d.Status == NotificationDeliveryStatus.CircuitOpen), ct);
        return new AdminDashboardCounts(pending, reports, failed);
    }
}
