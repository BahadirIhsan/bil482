using System.Text.Json;
using FluentAssertions;
using IndustryApp.Application.Reports;
using IndustryApp.Domain.Common;
using IndustryApp.Infrastructure.Persistence;
using IndustryApp.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IndustryApp.IntegrationTests.Uc03;

/// <summary>UC-03 gerçek PostgreSQL üzerinde: ustanın iş detayı kapalı teklif kuralını (K-06) korur.</summary>
[Collection(PostgresCollection.Name)]
public sealed class MechanicJobIntegrationTests(PostgresFixture fixture)
{
    // TC-03.4.1
    [Fact]
    public async Task MechanicJobDetail_NeverContainsOtherOffers()
    {
        // 3 usta teklif verdi; ilk usta kendi iş detayını açar.
        var s = await Uc04TestData.CreateAsync(fixture, mechanicCount: 3);
        var viewer = s.MechanicIds[0];

        await using (var scope = fixture.ScopeFor(viewer))
        {
            var result = await scope.ServiceProvider.GetRequiredService<IMechanicJobService>()
                .GetAsync(s.ReportId, CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value.MyOffer!.Id.Should().Be(s.OfferIds[0]);

            // Yanıtın tamamı JSON'a çevrildiğinde diğer ustaların teklif kimlikleri hiçbir yerde geçmez.
            var json = JsonSerializer.Serialize(result.Value);
            json.Should().NotContain(s.OfferIds[1].ToString()).And.NotContain(s.OfferIds[2].ToString());
        }

        await using var check = fixture.Services.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.ReportMatches.SingleAsync(m => m.ReportId == s.ReportId && m.MechanicId == viewer))
            .ViewedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task MechanicJobDetail_NotMatchedMechanic_GetsNotMatched()
    {
        var s = await Uc04TestData.CreateAsync(fixture, mechanicCount: 1);

        await using var scope = fixture.ScopeFor(Guid.NewGuid());
        var result = await scope.ServiceProvider.GetRequiredService<IMechanicJobService>()
            .GetAsync(s.ReportId, CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.NotMatched);
    }
}
