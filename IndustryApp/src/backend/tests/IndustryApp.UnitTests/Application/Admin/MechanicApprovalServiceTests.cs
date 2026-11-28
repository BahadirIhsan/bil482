using FluentAssertions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Admin;
using IndustryApp.Application.Admin.Contracts;
using IndustryApp.Domain.Accounts;
using IndustryApp.Domain.Common;
using IndustryApp.Domain.Events;
using IndustryApp.Domain.Reports;
using IndustryApp.UnitTests.Domain;
using NSubstitute;

namespace IndustryApp.UnitTests.Application.Admin;

/// <summary>YA-01 · FR-01.3 · Usta onayı: onay ve ret olay üretir, kurallar MechanicProfile'dadır.</summary>
public sealed class MechanicApprovalServiceTests
{
    private readonly ServiceTestContext _ctx = new();
    private readonly IMechanicProfileRepository _mechanics = Substitute.For<IMechanicProfileRepository>();
    private readonly MechanicApprovalService _service;

    public MechanicApprovalServiceTests()
    {
        _service = new MechanicApprovalService(_mechanics, _ctx.UnitOfWork, _ctx.CurrentUser, _ctx.Clock);
    }

    // TC-01.3.2
    [Fact]
    public async Task Approve_PendingMechanic_RaisesMechanicApprovedEvent()
    {
        var profile = PendingMechanic();

        var result = await _service.ApproveAsync(profile.Id, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        profile.ApprovalStatus.Should().Be(MechanicApprovalStatus.Approved);
        profile.ApprovedBy.Should().Be(_ctx.UserId);
        profile.DomainEvents.Should().ContainSingle(e => e is MechanicApprovedEvent);
        await _ctx.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Approve_AlreadyApproved_ThrowsInvalidStatus()
    {
        var profile = PendingMechanic();
        await _service.ApproveAsync(profile.Id, CancellationToken.None);

        var act = () => _service.ApproveAsync(profile.Id, CancellationToken.None);

        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(ErrorCodes.MechanicInvalidStatus);
    }

    [Fact]
    public async Task Reject_PendingMechanic_StoresReasonAndRaisesEvent()
    {
        var profile = PendingMechanic();

        var result = await _service.RejectAsync(new Reject(profile.Id, "Vergi levhası okunmuyor"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        profile.ApprovalStatus.Should().Be(MechanicApprovalStatus.Rejected);
        profile.RejectionReason.Should().Be("Vergi levhası okunmuyor");
        profile.DomainEvents.Should().ContainSingle(e => e is MechanicRejectedEvent);
    }

    [Fact]
    public async Task Approve_UnknownMechanic_ReturnsNotFound()
    {
        var result = await _service.ApproveAsync(Guid.NewGuid(), CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.MechanicNotFound);
    }

    private MechanicProfile PendingMechanic()
    {
        var profile = MechanicProfile.Create(
            Guid.NewGuid(), "Usta Oto", "1234567890", "Ankara", "Ostim", "Ostim OSB",
            new GeoLocation(39.97, 32.75), [1], DomainTestData.Now);
        _mechanics.GetAsync(profile.Id, Arg.Any<CancellationToken>()).Returns(profile);
        return profile;
    }

    private sealed record Reject(Guid MechanicId, string Reason) : IRejectMechanicRequest;
}
