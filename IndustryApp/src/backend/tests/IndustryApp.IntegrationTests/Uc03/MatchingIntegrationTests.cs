using FluentAssertions;
using IndustryApp.Application.Accounts;
using IndustryApp.Application.Matching;
using IndustryApp.Domain.Accounts;
using IndustryApp.Domain.Common;
using IndustryApp.Domain.Events;
using IndustryApp.Infrastructure.Events;
using IndustryApp.Infrastructure.Persistence;
using IndustryApp.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IndustryApp.IntegrationTests.Uc03;

/// <summary>
/// UC-03 eşleştirme gerçek PostgreSQL üzerinde (FR-03.1): şehir stratejisinin SQL sorgusu + filtre zinciri + report_matches
/// + commit sonrası MechanicsMatchedEvent. Her test kendine ait bir il adı kullanır; diğer testlerin ustaları karışmaz.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class MatchingIntegrationTests(PostgresFixture fixture)
{
    [Fact]
    public async Task MatchAsync_CityStrategy_MatchesOnlyEligibleMechanics_AndQueuesEventAfterCommit()
    {
        var city = $"Test-{Guid.NewGuid():N}"[..20];
        var (leafId, rootId, otherRootId) = await CategoriesAsync();
        var customerId = Guid.NewGuid();
        var reportId = Guid.NewGuid();
        var eligible = Guid.NewGuid();
        var pending = Guid.NewGuid();
        var unavailable = Guid.NewGuid();
        var otherSpecialty = Guid.NewGuid();
        var otherCity = Guid.NewGuid();

        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await InsertUserAsync(db, customerId);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO customer_profiles (user_id, city, district) VALUES ({customerId}, {city}, 'Merkez')");
            await InsertMechanicAsync(db, eligible, city, "Approved", true, rootId);
            await InsertMechanicAsync(db, pending, city, "PendingApproval", true, rootId);
            await InsertMechanicAsync(db, unavailable, city, "Approved", false, rootId);
            await InsertMechanicAsync(db, otherSpecialty, city, "Approved", true, otherRootId);
            await InsertMechanicAsync(db, otherCity, city + "X", "Approved", true, rootId);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO accident_reports (id, customer_id, vehicle_type_id, city, district, latitude, longitude, status, expires_at)
                VALUES ({reportId}, {customerId}, (SELECT id FROM vehicle_types WHERE code = 'CAR'), {city}, 'Merkez', 39.92, 32.85, 'Open', now() + interval '72 hours')
                """);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO report_damage_items (report_id, damage_category_id, severity) VALUES ({reportId}, {leafId}, 'Medium')");
        }

        MatchingResult result;
        await using (var scope = fixture.Services.CreateAsyncScope())
            result = await scope.ServiceProvider.GetRequiredService<IMatchingService>().MatchAsync(reportId, CancellationToken.None);

        // Strateji SQL'i ili ve uzmanlığı daraltır (3 aday); zincir onaysız ve müsait olmayanı eler.
        result.StrategyCode.Should().Be("CITY");
        result.CandidateCount.Should().Be(3);
        result.MatchedMechanicIds.Should().Equal(eligible);
        result.Trace.Select(t => (t.Filter, t.Removed)).Should().Contain([("ApprovedAndActive", 1), ("Availability", 1)]);

        await using (var check = fixture.Services.CreateAsyncScope())
        {
            var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.ReportMatches.Where(m => m.ReportId == reportId).Select(m => m.MechanicId).ToListAsync()).Should().Equal(eligible);
        }

        DrainEvents().OfType<MechanicsMatchedEvent>().Should().ContainSingle(e => e.ReportId == reportId)
            .Which.MechanicIds.Should().Equal(eligible);

        // İkinci çağrı idempotent: yeni eşleşme ve yeni olay yok.
        await using (var scope = fixture.Services.CreateAsyncScope())
            (await scope.ServiceProvider.GetRequiredService<IMatchingService>().MatchAsync(reportId, CancellationToken.None))
                .MatchedMechanicIds.Should().BeEmpty();
        DrainEvents().OfType<MechanicsMatchedEvent>().Should().NotContain(e => e.ReportId == reportId);

        // Usta paneli (PAT-01.2) aynı veriden "yeni iş" sayar.
        await using (var scope = fixture.ScopeFor(eligible))
        {
            scope.ServiceProvider.GetRequiredService<TestCurrentUser>().Roles = [RoleNames.Mechanic];
            var dashboard = await scope.ServiceProvider.GetRequiredService<IAccountService>().GetDashboardAsync(CancellationToken.None);
            dashboard.Value.Role.Should().Be(RoleNames.Mechanic);
            dashboard.Value.Summary.Should().Contain(s => s.Key == "mechanic.newJobs" && s.Value == 1);
        }
    }

    private List<IDomainEvent> DrainEvents()
    {
        var dispatcher = fixture.Services.GetRequiredService<InProcessEventDispatcher>();
        var events = new List<IDomainEvent>();
        while (dispatcher.Reader.TryRead(out var e))
            events.Add(e);
        return events;
    }

    private async Task<(int LeafId, int RootId, int OtherRootId)> CategoriesAsync()
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var leaf = await db.DamageCategories.AsNoTracking().Where(c => c.Level == 3 && c.IsActive).OrderBy(c => c.Id).FirstAsync();
        var rootId = leaf.EffectiveRootId;
        var other = await db.DamageCategories.AsNoTracking().Where(c => c.Level == 1 && c.Id != rootId).OrderBy(c => c.Id).FirstAsync();
        return (leaf.Id, rootId, other.Id);
    }

    private static Task<int> InsertUserAsync(AppDbContext db, Guid id)
    {
        var email = $"{id:N}@test.local";
        return db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO users (id, full_name, user_name, normalized_user_name, email, normalized_email, phone_number)
            VALUES ({id}, 'Test Kullanıcı', {email}, {email.ToUpperInvariant()}, {email}, {email.ToUpperInvariant()}, '05321234567')
            """);
    }

    private static async Task InsertMechanicAsync(AppDbContext db, Guid id, string city, string status, bool available, int specialtyId)
    {
        await InsertUserAsync(db, id);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO mechanic_profiles (user_id, workshop_name, tax_number, city, district, address, latitude, longitude, approval_status, is_available)
            VALUES ({id}, 'Atölye', {id.ToString("N")[..10]}, {city}, 'Merkez', 'Adres', 39.95, 32.80, {status}, {available})
            """);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO mechanic_specialties (mechanic_id, damage_category_id) VALUES ({id}, {specialtyId})");
    }
}
