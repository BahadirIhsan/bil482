using FluentAssertions;
using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Accounts;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Application.Accounts.Factories;
using IndustryApp.Application.Accounts.Validators;
using IndustryApp.Application.Common;
using IndustryApp.Domain.Accounts;
using IndustryApp.Domain.Catalog;
using IndustryApp.Domain.Reports;
using IndustryApp.UnitTests.Domain;
using NSubstitute;

namespace IndustryApp.UnitTests.Application.Accounts;

/// <summary>UC-01 profil düzenleme (endpoint 8, 9) ve me yanıtındaki profil alanları.</summary>
public sealed class AccountProfileTests
{
    private readonly ServiceTestContext _ctx = new();
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly ICustomerProfileRepository _customers = Substitute.For<ICustomerProfileRepository>();
    private readonly IMechanicProfileRepository _mechanics = Substitute.For<IMechanicProfileRepository>();
    private readonly IDamageCategoryRepository _categories = Substitute.For<IDamageCategoryRepository>();
    private readonly IUserConsentRepository _consents = Substitute.For<IUserConsentRepository>();
    private readonly AccountService _service;

    public AccountProfileTests()
    {
        _identity.UpdateProfileAsync(default, default!, default!, default).ReturnsForAnyArgs(Result.Success());
        _service = new AccountService(
            _identity, _ctx.CurrentUser, Array.Empty<IDashboardFactory>(), _customers, _mechanics, _categories, _consents, _ctx.UnitOfWork, _ctx.Clock);
    }

    private MechanicProfile Mechanic() =>
        MechanicProfile.Create(_ctx.UserId, "Usta Atölye", "1234567890", "Ankara", "Çankaya", "Adres", new GeoLocation(39.9, 32.8), [1], DomainTestData.Now);

    private sealed record MechanicUpdate(
        string FullName, string Phone, string WorkshopName, string City, string District, string Address,
        double Latitude, double Longitude, IReadOnlyCollection<int> SpecialtyCategoryIds, short DailyCapacity) : IUpdateMechanicProfileRequest;

    private sealed record CustomerUpdate(string FullName, string Phone, string City, string? District) : IUpdateCustomerProfileRequest;

    [Fact]
    public async Task UpdateMechanic_ReplacesSpecialties_KeepsTaxNumberAndStatus()
    {
        var profile = Mechanic();
        _mechanics.GetAsync(_ctx.UserId, Arg.Any<CancellationToken>()).Returns(profile);
        _categories.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([DamageCategory.Create("BODY", "Kaporta", 1).WithId(2), DamageCategory.Create("GLASS", "Cam", 2).WithId(3)]);

        var result = await _service.UpdateMechanicProfileAsync(
            new MechanicUpdate("Yeni Ad", "05329876543", "Yeni Atölye", "İzmir", "Konak", "Yeni adres", 38.4, 27.1, [2, 3], 8),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        profile.WorkshopName.Should().Be("Yeni Atölye");
        profile.City.Should().Be("İzmir");
        profile.DailyCapacity.Should().Be(8);
        profile.Specialties.Select(s => s.DamageCategoryId).Should().BeEquivalentTo([2, 3]);
        profile.TaxNumber.Should().Be("1234567890");
        profile.ApprovalStatus.Should().Be(MechanicApprovalStatus.PendingApproval);
        await _identity.Received(1).UpdateProfileAsync(_ctx.UserId, "Yeni Ad", "05329876543", Arg.Any<CancellationToken>());
        await _ctx.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateMechanic_SubCategorySpecialty_ReturnsInvalidSpecialty()
    {
        _mechanics.GetAsync(_ctx.UserId, Arg.Any<CancellationToken>()).Returns(Mechanic());
        var parent = DamageCategory.Create("BODY", "Kaporta", 1).WithId(2);
        _categories.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([DamageCategory.Create("BODY_FRONT", "Ön", 1, parent).WithId(5)]);

        var result = await _service.UpdateMechanicProfileAsync(
            new MechanicUpdate("Ad", "05329876543", "A", "Ankara", "Çankaya", "Adres", 39.9, 32.8, [5], 5), CancellationToken.None);

        result.Error.Should().Be(Errors.Auth.InvalidSpecialty);
        await _identity.DidNotReceiveWithAnyArgs().UpdateProfileAsync(default, default!, default!, default);
    }

    [Fact]
    public async Task UpdateCustomer_UpdatesCityAndUserFields()
    {
        var profile = CustomerProfile.Create(_ctx.UserId, "Ankara", null, DomainTestData.Now);
        _customers.GetAsync(_ctx.UserId, Arg.Any<CancellationToken>()).Returns(profile);

        var result = await _service.UpdateCustomerProfileAsync(new CustomerUpdate("Müşteri", "05321112233", "Bursa", "Nilüfer"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        profile.City.Should().Be("Bursa");
        profile.District.Should().Be("Nilüfer");
        await _identity.Received(1).UpdateProfileAsync(_ctx.UserId, "Müşteri", "05321112233", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateCustomer_NoProfile_ReturnsProfileNotFound()
    {
        var result = await _service.UpdateCustomerProfileAsync(new CustomerUpdate("A", "05321112233", "Bursa", null), CancellationToken.None);

        result.Error.Should().Be(Errors.Accounts.ProfileNotFound);
    }

    [Fact]
    public async Task GetMe_Mechanic_IncludesProfileRejectionReasonAndConsents()
    {
        var profile = Mechanic();
        profile.Reject("Vergi levhası okunmuyor", DomainTestData.Now.AddHours(1));
        _mechanics.GetAsync(_ctx.UserId, Arg.Any<CancellationToken>()).Returns(profile);
        var claims = Substitute.For<IUserTokenClaims>();
        claims.UserId.Returns(_ctx.UserId);
        claims.Roles.Returns([RoleNames.Mechanic]);
        claims.MechanicStatus.Returns("Rejected");
        _identity.GetClaimsAsync(_ctx.UserId, Arg.Any<CancellationToken>()).Returns(claims);
        var contact = Substitute.For<IUserContact>();
        contact.Phone.Returns("05321234567");
        _identity.GetContactAsync(_ctx.UserId, Arg.Any<CancellationToken>()).Returns(contact);
        _consents.ListByUserAsync(_ctx.UserId, Arg.Any<CancellationToken>())
            .Returns([new ConsentResponse("TERMS_OF_USE", "Kullanım Koşulları", "1.0", DomainTestData.Now)]);

        var me = (await _service.GetMeAsync(CancellationToken.None)).Value;

        me.Customer.Should().BeNull();
        me.Mechanic!.RejectionReason.Should().Be("Vergi levhası okunmuyor");
        me.Mechanic.TaxNumber.Should().Be("1234567890");
        me.Consents.Should().ContainSingle(c => c.Code == "TERMS_OF_USE");
    }

    [Fact]
    public void MechanicProfileValidator_RejectsZeroCapacityAndBadPhone()
    {
        var result = new UpdateMechanicProfileValidator().Validate(
            new MechanicUpdate("Ad", "5321234567", "A", "Ankara", "Çankaya", "Adres", 39.9, 32.8, [1], 0));

        result.Errors.Select(e => e.PropertyName).Should().Contain(["Phone", "DailyCapacity"]);
    }
}
