using FluentAssertions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Matching;
using IndustryApp.Application.Matching.Filters;
using IndustryApp.Application.Matching.Strategies;
using IndustryApp.UnitTests.Domain;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using static IndustryApp.UnitTests.Application.Matching.MatchingTestData;

namespace IndustryApp.UnitTests.Application.Matching;

/// <summary>PAT-03.2 Strategy: politika Matching:Strategy ayarından seçilir; bilinmeyen kod açılışta reddedilir.</summary>
public sealed class MatchingStrategyTests
{
    private readonly IMechanicProfileRepository _mechanics = Substitute.For<IMechanicProfileRepository>();

    private IMatchingStrategy[] Strategies(string code) =>
        [new CityMatchingStrategy(_mechanics), new RadiusMatchingStrategy(_mechanics, Options(code))];

    /// <summary>TC-03.1.2 · Ayardaki kod hangi stratejiyi gösteriyorsa o çalışır ve doğru sorguyu çağırır.</summary>
    [Theory]
    [InlineData("CITY", typeof(CityMatchingStrategy))]
    [InlineData("RADIUS", typeof(RadiusMatchingStrategy))]
    [InlineData("radius", typeof(RadiusMatchingStrategy))]
    public async Task StrategyResolver_UsesConfiguredStrategy(string code, Type expected)
    {
        var strategy = new MatchingStrategyResolver(Strategies(code), Options(code)).Resolve();
        await strategy.FindCandidatesAsync(Context(DomainTestData.Now), CancellationToken.None);

        strategy.Should().BeOfType(expected);
        if (expected == typeof(CityMatchingStrategy))
            await _mechanics.Received(1).FindCandidatesByCityAsync("Ankara", Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>());
        else
            await _mechanics.Received(1).FindCandidatesWithinRadiusAsync(39.92, 32.85, 15, Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void OptionsValidator_UnknownStrategyOrFilter_Fails()
    {
        var services = new ServiceCollection();
        services.AddScoped<IMatchingStrategy>(_ => new CityMatchingStrategy(_mechanics));
        services.AddScoped<IMechanicFilter, AvailabilityFilter>();
        var validator = new MatchingOptionsValidator(services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>());

        validator.Validate(null, Options("CITY", ["Availability"]).Value).Succeeded.Should().BeTrue();
        validator.Validate(null, Options("NEAREST", ["Availability"]).Value).Failures.Should().ContainSingle(f => f.Contains("NEAREST"));
        validator.Validate(null, Options("CITY", ["Availability", "Rating"]).Value).Failures.Should().ContainSingle(f => f.Contains("Rating"));
    }
}
