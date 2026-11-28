using FluentAssertions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Reports;
using IndustryApp.Application.Reports.Contracts;
using IndustryApp.Domain.Accounts;
using IndustryApp.Domain.Common;
using IndustryApp.Domain.Reports;
using IndustryApp.UnitTests.Domain;
using NSubstitute;

namespace IndustryApp.UnitTests.Application.Reports;

/// <summary>
/// UC-03 · FR-03.4 · Ustanın iş detayı ve müsaitliği: yalnızca eşleşmiş usta görür, detayda yalnızca kendi teklifi
/// vardır (K-06), ilk açılış "görüldü" olarak kaydedilir.
/// </summary>
public sealed class MechanicJobServiceTests
{
    private readonly ServiceTestContext _ctx = new();
    private readonly IReportMatchRepository _matches = Substitute.For<IReportMatchRepository>();
    private readonly IOfferRepository _offers = Substitute.For<IOfferRepository>();
    private readonly IMechanicProfileRepository _mechanics = Substitute.For<IMechanicProfileRepository>();
    private readonly MechanicJobService _service;

    public MechanicJobServiceTests()
    {
        _service = new MechanicJobService(
            _ctx.Reports,
            _matches,
            _offers,
            _mechanics,
            Substitute.For<IVehicleTypeRepository>(),
            Substitute.For<IDamageCategoryRepository>(),
            _ctx.UnitOfWork,
            _ctx.CurrentUser,
            _ctx.Clock);
    }

    [Fact]
    public async Task GetJob_NotMatched_ReturnsForbidden()
    {
        var report = DomainTestData.OpenReport();
        _ctx.Returns(report);

        var result = await _service.GetAsync(report.Id, CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.NotMatched);
        await _ctx.Reports.DidNotReceiveWithAnyArgs().GetWithDetailsAsync(default, default);
    }

    [Fact]
    public async Task GetJob_Matched_ReturnsOnlyOwnOfferAndMarksViewed()
    {
        var report = MatchedReport(out var otherMechanicId);
        var mine = DomainTestData.OfferFor(report, _ctx.UserId, labor: 4000m);
        DomainTestData.OfferFor(report, otherMechanicId, labor: 2500m);
        _offers.GetByReportAndMechanicAsync(report.Id, _ctx.UserId, Arg.Any<CancellationToken>()).Returns(mine);

        var result = await _service.GetAsync(report.Id, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.MyOffer!.Id.Should().Be(mine.Id);
        result.Value.MyOffer!.TotalPrice.Should().Be(4000m);
        result.Value.CanSubmitOffer.Should().BeFalse();
        result.Value.PhotoIds.Should().HaveCount(report.Photos.Count);
        await _matches.Received(1).MarkViewedAsync(report.Id, _ctx.UserId, _ctx.Now, Arg.Any<CancellationToken>());
        await _ctx.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetJob_MatchedWithoutOffer_CanSubmitWhileOpen()
    {
        var report = MatchedReport(out _);

        var result = await _service.GetAsync(report.Id, CancellationToken.None);

        result.Value.MyOffer.Should().BeNull();
        result.Value.CanSubmitOffer.Should().BeTrue();
        result.Value.Status.Should().Be(ReportStatus.Open);
    }

    [Fact]
    public async Task SetAvailability_UpdatesProfile()
    {
        var profile = MechanicProfile.Create(
            _ctx.UserId, "Usta Oto", "1234567890", "Ankara", "Çankaya", "Sanayi Sitesi 1. Cadde",
            new GeoLocation(39.92, 32.85), [1], DomainTestData.Now);
        _mechanics.GetAsync(_ctx.UserId, Arg.Any<CancellationToken>()).Returns(profile);

        var result = await _service.SetAvailabilityAsync(new Availability(false), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        profile.IsAvailable.Should().BeFalse();
        await _ctx.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>Açık rapor; geçerli kullanıcı ve bir başka usta eşleşmiş.</summary>
    private AccidentReport MatchedReport(out Guid otherMechanicId)
    {
        otherMechanicId = Guid.NewGuid();
        var report = DomainTestData.OpenReport();
        report.RecordMatches("CITY", [(_ctx.UserId, null), (otherMechanicId, null)], DomainTestData.Now);
        _ctx.Returns(report);
        _matches.MarkViewedAsync(report.Id, _ctx.UserId, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns(true);
        return report;
    }

    private sealed record Availability(bool IsAvailable) : ISetAvailabilityRequest;
}
