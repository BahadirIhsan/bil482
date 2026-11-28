using FluentAssertions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Matching;
using IndustryApp.Application.Matching.Filters;
using IndustryApp.Application.Matching.Strategies;
using IndustryApp.Domain.Accounts;
using IndustryApp.Domain.Events;
using IndustryApp.Domain.Reports;
using IndustryApp.UnitTests.Domain;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using static IndustryApp.UnitTests.Application.Matching.MatchingTestData;

namespace IndustryApp.UnitTests.Application.Matching;

/// <summary>UC-03 eşleştirme akışı (FR-03.1): strateji → zincir → sınır → report_matches → MechanicsMatchedEvent.</summary>
public sealed class MatchingServiceTests
{
    private readonly ServiceTestContext _ctx = new();
    private readonly IMechanicProfileRepository _mechanics = Substitute.For<IMechanicProfileRepository>();
    private readonly IDamageCategoryRepository _categories = Substitute.For<IDamageCategoryRepository>();
    private readonly IReportMatchRepository _matches = Substitute.For<IReportMatchRepository>();
    private readonly AccidentReport _report = DomainTestData.OpenReport();

    public MatchingServiceTests()
    {
        _report.ClearDomainEvents();
        _ctx.Returns(_report);
        _categories.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([DomainTestData.Category().WithId(BodyRootId)]);
        _mechanics.CountAcceptedTodayAsync(default!, default, default).ReturnsForAnyArgs(new Dictionary<Guid, int>());
    }

    private MatchingService Service(int max = 20)
    {
        var options = Options(max: max);
        IMechanicFilter[] filters = [new ApprovedAndActiveFilter(), new SpecialtyFilter(), new AvailabilityFilter(), new DailyCapacityFilter(_mechanics)];
        return new MatchingService(
            _ctx.Reports, _categories, _matches,
            new MatchingStrategyResolver([new CityMatchingStrategy(_mechanics)], options),
            new MechanicFilterChainBuilder(filters, options),
            _ctx.UnitOfWork, _ctx.Clock, options, NullLogger<MatchingService>.Instance);
    }

    private void CityReturns(params MechanicCandidate[] candidates) =>
        _mechanics.FindCandidatesByCityAsync("Ankara", Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>()).Returns(candidates);

    /// <summary>TC-03.1.3 · Zincirden kimse geçmezse eşleşme yazılmaz ama boş MechanicsMatchedEvent yayınlanır (alt. akış 2a).</summary>
    [Fact]
    public async Task MatchAsync_NoCandidate_PublishesEmptyMatchedEvent()
    {
        CityReturns(Candidate(status: MechanicApprovalStatus.PendingApproval), Candidate(available: false));

        var result = await Service().MatchAsync(_report.Id, CancellationToken.None);

        result.MatchedMechanicIds.Should().BeEmpty();
        _report.Matches.Should().BeEmpty();
        _report.DomainEvents.OfType<MechanicsMatchedEvent>().Should().ContainSingle()
            .Which.MechanicIds.Should().BeEmpty();
        await _ctx.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MatchAsync_SavesSurvivorsUpToLimit_AndPublishesTheirIds()
    {
        var a = Candidate();
        var b = Candidate();
        var c = Candidate();
        CityReturns(a, Candidate(active: false), b, c);

        var result = await Service(max: 2).MatchAsync(_report.Id, CancellationToken.None);

        result.StrategyCode.Should().Be("CITY");
        result.CandidateCount.Should().Be(4);
        result.MatchedMechanicIds.Should().Equal(a.MechanicId, b.MechanicId);
        _report.Matches.Select(m => m.MechanicId).Should().Equal(a.MechanicId, b.MechanicId);
        _report.DomainEvents.OfType<MechanicsMatchedEvent>().Single().MechanicIds.Should().Equal(a.MechanicId, b.MechanicId);
        await _matches.Received(1).AddRangeAsync(Arg.Is<IEnumerable<ReportMatch>>(m => m.Count() == 2), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MatchAsync_Twice_SkipsExistingMatches()
    {
        var a = Candidate();
        CityReturns(a);
        await Service().MatchAsync(_report.Id, CancellationToken.None);
        _report.ClearDomainEvents();

        var second = await Service().MatchAsync(_report.Id, CancellationToken.None);

        second.MatchedMechanicIds.Should().BeEmpty();
        _report.Matches.Should().ContainSingle();
        _report.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task MatchAsync_ReportNotOpen_DoesNothing()
    {
        _report.Cancel(DomainTestData.Now.AddMinutes(5));
        _report.ClearDomainEvents();

        var result = await Service().MatchAsync(_report.Id, CancellationToken.None);

        result.Skipped.Should().BeTrue();
        await _mechanics.DidNotReceiveWithAnyArgs().FindCandidatesByCityAsync(default!, default!, default);
        await _ctx.UnitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }
}
