using System.Reflection;
using System.Security.Claims;
using FluentAssertions;
using IndustryApp.Application.Admin;
using IndustryApp.Domain.Accounts;
using IndustryApp.Infrastructure.Identity;
using IndustryApp.Infrastructure.Persistence;
using IndustryApp.IntegrationTests.Infrastructure;
using IndustryApp.WebApi.Controllers;
using IndustryApp.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndustryApp.IntegrationTests.Uc01;

/// <summary>
/// UC-01 · FR-01.3 / YA-01 gerçek PostgreSQL üzerinde: onay bekleyen usta teklif ucunun politikasından geçemez; admin
/// onayından sonra veritabanından okunan durumla aynı politika geçer. Politika, uygulamanın kendi kayıt kodundan
/// (AddApiAuthentication) ve teklif ucunun kendi [Authorize] niteliğinden okunur.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class MechanicApprovalIntegrationTests(PostgresFixture fixture)
{
    // TC-01.3.1
    [Fact]
    public async Task PendingMechanic_CannotSubmitOffer()
    {
        var mechanicId = await InsertPendingMechanicAsync();
        var policy = SubmitOfferPolicy();
        using var auth = AuthorizationServices();
        var authorization = auth.GetRequiredService<IAuthorizationService>();

        var pending = await authorization.AuthorizeAsync(await PrincipalFromDatabaseAsync(mechanicId), policy);
        pending.Succeeded.Should().BeFalse();

        // approved_by users tablosuna bağlıdır; onaylayan gerçek bir admin kullanıcısıdır.
        var adminId = await InsertUserAsync("Test Admin", "05001112233");
        await using (var scope = fixture.ScopeFor(adminId))
        {
            var approve = await scope.ServiceProvider.GetRequiredService<IMechanicApprovalService>()
                .ApproveAsync(mechanicId, CancellationToken.None);
            approve.IsSuccess.Should().BeTrue();
        }

        var approved = await authorization.AuthorizeAsync(await PrincipalFromDatabaseAsync(mechanicId), policy);
        approved.Succeeded.Should().BeTrue();
    }

    /// <summary>POST /api/offers ucunun [Authorize] politikası (endpoint 23).</summary>
    private static string SubmitOfferPolicy() =>
        typeof(OffersController).GetMethod(nameof(OffersController.Submit))!
            .GetCustomAttribute<AuthorizeAttribute>()!.Policy!;

    /// <summary>Uygulamanın kendi politika kayıtları; JWT ayarları yalnızca kaydın çalışması için verilir.</summary>
    private static ServiceProvider AuthorizationServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "industryapp-test",
                ["Jwt:Audience"] = "industryapp-test",
                ["Jwt:SigningKey"] = "integration-test-signing-key-at-least-32-bytes!",
                ["Jwt:AccessTokenMinutes"] = "30",
                ["Jwt:RefreshTokenDays"] = "7"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApiAuthentication(configuration);
        return services.BuildServiceProvider();
    }

    /// <summary>Token'daki claim'ler: rol ve veritabanındaki güncel onay durumu (refresh'te olduğu gibi).</summary>
    private async Task<ClaimsPrincipal> PrincipalFromDatabaseAsync(Guid mechanicId)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var status = await db.MechanicProfiles.Where(m => m.Id == mechanicId).Select(m => m.ApprovalStatus).SingleAsync();

        var identity = new ClaimsIdentity(
            [
                new Claim("sub", mechanicId.ToString()),
                new Claim("role", RoleNames.Mechanic),
                new Claim(JwtTokenService.MechanicStatusClaim, status.ToString())
            ],
            authenticationType: "Test",
            nameType: "name",
            roleType: "role");
        return new ClaimsPrincipal(identity);
    }

    private async Task<Guid> InsertPendingMechanicAsync()
    {
        var id = await InsertUserAsync("Bekleyen Usta", "05449998877");

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO mechanic_profiles (user_id, workshop_name, tax_number, city, district, address, latitude, longitude, approval_status)
            VALUES ({id}, 'Bekleyen Atölye', {id.ToString("N")[..10]}, 'Ankara', 'Ostim', 'Ostim OSB', 39.97, 32.75, 'PendingApproval')
            """);
        return id;
    }

    private async Task<Guid> InsertUserAsync(string fullName, string phone)
    {
        var id = Guid.NewGuid();
        var email = $"{id:N}@test.local";

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO users (id, full_name, user_name, normalized_user_name, email, normalized_email, phone_number)
            VALUES ({id}, {fullName}, {email}, {email.ToUpperInvariant()}, {email}, {email.ToUpperInvariant()}, {phone})
            """);
        return id;
    }
}
