using IndustryApp.Application.Common.Options;
using IndustryApp.Application.Matching;
using IndustryApp.Domain.Accounts;
using Microsoft.Extensions.Options;

namespace IndustryApp.UnitTests.Application.Matching;

internal static class MatchingTestData
{
    public const int BodyRootId = 1;

    public static readonly string[] AllFilters = ["ApprovedAndActive", "Specialty", "Availability", "DailyCapacity"];

    public static MechanicCandidate Candidate(
        MechanicApprovalStatus status = MechanicApprovalStatus.Approved,
        bool active = true,
        bool available = true,
        short capacity = 5,
        int specialty = BodyRootId,
        double? distanceKm = null) =>
        new(Guid.NewGuid(), "Ankara", 39.9, 32.8, status, active, available, capacity, [specialty], distanceKm);

    public static IOptions<MatchingOptions> Options(string strategy = "CITY", string[]? filters = null, int max = 20) =>
        Microsoft.Extensions.Options.Options.Create(new MatchingOptions
        {
            Strategy = strategy,
            DefaultRadiusKm = 15,
            MaxMechanicsPerReport = max,
            Filters = filters ?? AllFilters
        });

    public static MatchingContext Context(DateTimeOffset now) =>
        new(Guid.NewGuid(), "Ankara", 39.92, 32.85, [BodyRootId], now);
}
