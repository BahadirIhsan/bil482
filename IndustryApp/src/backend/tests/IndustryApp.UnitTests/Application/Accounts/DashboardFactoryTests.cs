using FluentAssertions;
using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Accounts;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Application.Accounts.Factories;
using IndustryApp.Application.Common;
using IndustryApp.Domain.Accounts;
using NSubstitute;

namespace IndustryApp.UnitTests.Application.Accounts;

/// <summary>PAT-01.2 Abstract Factory: her rol menü, özet ve hızlı işlemi kendi ailesinden alır.</summary>
public sealed class DashboardFactoryTests
{
    private readonly ServiceTestContext _ctx = new();
    private readonly IDashboardReadRepository _counts = Substitute.For<IDashboardReadRepository>();

    public DashboardFactoryTests()
    {
        _counts.GetCustomerCountsAsync(default, default).ReturnsForAnyArgs(new CustomerDashboardCounts(2, 5, 1));
        _counts.GetMechanicCountsAsync(default, default, default).ReturnsForAnyArgs(new MechanicDashboardCounts(3, 4, 1, 5, true));
        _counts.GetAdminCountsAsync(default, default).ReturnsForAnyArgs(new AdminDashboardCounts(6, 7, 8));
    }

    private IDashboardFactory[] Factories() =>
    [
        new CustomerDashboardFactory(_counts),
        new MechanicDashboardFactory(_counts, _ctx.Clock),
        new AdminDashboardFactory(_counts, _ctx.Clock)
    ];

    private AccountService ServiceFor(params string[] roles)
    {
        _ctx.CurrentUser.IsInRole(Arg.Any<string>()).Returns(call => roles.Contains(call.Arg<string>()));
        return new AccountService(
            Substitute.For<IIdentityService>(), _ctx.CurrentUser, Factories(),
            Substitute.For<ICustomerProfileRepository>(), Substitute.For<IMechanicProfileRepository>(),
            Substitute.For<IDamageCategoryRepository>(), Substitute.For<IUserConsentRepository>(), _ctx.UnitOfWork, _ctx.Clock);
    }

    /// <summary>TC-01.4.1 · Üç rolün menü, özet ve hızlı işlem anahtarları kendi önekini taşır ve kesişmez.</summary>
    [Fact]
    public async Task DashboardFactory_EachRole_ReturnsOwnFamily()
    {
        var families = new Dictionary<string, HashSet<string>>();
        foreach (var factory in Factories())
        {
            var prefix = factory.Role.ToLowerInvariant() + ".";
            var keys = factory.CreateMenu().Select(m => m.Key)
                .Concat((await factory.CreateSummaryAsync(_ctx.UserId, CancellationToken.None)).Select(s => s.Key))
                .Concat(factory.CreateQuickActions().Select(q => q.Key))
                .ToList();

            keys.Should().OnlyContain(k => k.StartsWith(prefix), $"{factory.Role} ailesi yalnızca kendi parçalarını üretir");
            families[factory.Role] = keys.ToHashSet();
        }

        families[RoleNames.Customer].Overlaps(families[RoleNames.Mechanic]).Should().BeFalse();
        families[RoleNames.Customer].Overlaps(families[RoleNames.Admin]).Should().BeFalse();
        families[RoleNames.Mechanic].Overlaps(families[RoleNames.Admin]).Should().BeFalse();
    }

    [Theory]
    [InlineData(RoleNames.Customer, "customer.")]
    [InlineData(RoleNames.Mechanic, "mechanic.")]
    [InlineData(RoleNames.Admin, "admin.")]
    public async Task GetDashboard_UsesFactoryOfCurrentRole(string role, string prefix)
    {
        var result = await ServiceFor(role).GetDashboardAsync(CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Role.Should().Be(role);
        result.Value.Menu.Should().OnlyContain(m => m.Key.StartsWith(prefix));
        result.Value.Summary.Should().OnlyContain(s => s.Key.StartsWith(prefix));
        result.Value.QuickActions.Should().OnlyContain(q => q.Key.StartsWith(prefix));
    }

    [Fact]
    public async Task GetDashboard_MechanicSummary_ShowsAcceptedTodayAgainstCapacity()
    {
        var result = await ServiceFor(RoleNames.Mechanic).GetDashboardAsync(CancellationToken.None);

        result.Value.Summary.Should().ContainSingle(s => s.Key == "mechanic.acceptedToday" && s.Value == 1 && s.Max == 5);
    }

    [Fact]
    public async Task GetDashboard_NoKnownRole_ReturnsUnknownRole()
    {
        var result = await ServiceFor().GetDashboardAsync(CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Auth.UnknownRole);
    }
}
