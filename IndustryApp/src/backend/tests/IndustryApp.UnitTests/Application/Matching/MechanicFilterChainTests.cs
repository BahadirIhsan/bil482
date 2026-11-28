using FluentAssertions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Matching.Filters;
using IndustryApp.Domain.Accounts;
using IndustryApp.UnitTests.Domain;
using NSubstitute;
using static IndustryApp.UnitTests.Application.Matching.MatchingTestData;

namespace IndustryApp.UnitTests.Application.Matching;

/// <summary>PAT-03.3 Chain of Responsibility + Template Method: filtre sırası ayardan gelir, her filtre kaç adayı elediğini yazar.</summary>
public sealed class MechanicFilterChainTests
{
    private readonly IMechanicProfileRepository _mechanics = Substitute.For<IMechanicProfileRepository>();

    private IMechanicFilter[] AllFilterInstances() =>
        [new DailyCapacityFilter(_mechanics), new AvailabilityFilter(), new SpecialtyFilter(), new ApprovedAndActiveFilter()];

    /// <summary>TC-03.1.1 · Onaysız, pasif, müsait olmayan, uzmanlığı uymayan ve kapasitesi dolu ustalar elenir.</summary>
    [Fact]
    public async Task FilterChain_ExcludesUnapprovedAndBusy()
    {
        var ok = Candidate();
        var pending = Candidate(status: MechanicApprovalStatus.PendingApproval);
        var inactive = Candidate(active: false);
        var otherSpecialty = Candidate(specialty: 99);
        var unavailable = Candidate(available: false);
        var full = Candidate(capacity: 2);
        _mechanics.CountAcceptedTodayAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, int> { [full.MechanicId] = 2, [ok.MechanicId] = 1 });
        var context = Context(DomainTestData.Now);

        var chain = new MechanicFilterChainBuilder(AllFilterInstances(), Options()).Build()!;
        var result = await chain.ApplyAsync(context, [ok, pending, inactive, otherSpecialty, unavailable, full], CancellationToken.None);

        result.Should().ContainSingle().Which.Should().Be(ok);
        context.TraceEntries.Select(t => (t.Filter, t.Removed)).Should().Equal(
            ("ApprovedAndActive", 2), ("Specialty", 1), ("Availability", 1), ("DailyCapacity", 1));
    }

    [Fact]
    public async Task Builder_FollowsConfiguredOrder_AndSkipsUnlistedFilters()
    {
        var unavailable = Candidate(available: false);
        var context = Context(DomainTestData.Now);

        var chain = new MechanicFilterChainBuilder(AllFilterInstances(), Options(filters: ["Availability", "ApprovedAndActive"])).Build()!;
        var result = await chain.ApplyAsync(context, [unavailable, Candidate()], CancellationToken.None);

        result.Should().ContainSingle();
        context.TraceEntries.Select(t => t.Filter).Should().Equal("Availability", "ApprovedAndActive");
        await _mechanics.DidNotReceiveWithAnyArgs().CountAcceptedTodayAsync(default!, default, default);
    }

    [Fact]
    public async Task Chain_StopsWhenNoCandidateLeft()
    {
        var context = Context(DomainTestData.Now);

        var chain = new MechanicFilterChainBuilder(AllFilterInstances(), Options()).Build()!;
        var result = await chain.ApplyAsync(context, [Candidate(status: MechanicApprovalStatus.Rejected)], CancellationToken.None);

        result.Should().BeEmpty();
        context.TraceEntries.Should().ContainSingle(t => t.Filter == "ApprovedAndActive");
    }

    [Fact]
    public void Builder_UnknownFilterName_Throws()
    {
        var act = () => new MechanicFilterChainBuilder(AllFilterInstances(), Options(filters: ["Rating"])).Build();

        act.Should().Throw<InvalidOperationException>().WithMessage("*Rating*");
    }
}
