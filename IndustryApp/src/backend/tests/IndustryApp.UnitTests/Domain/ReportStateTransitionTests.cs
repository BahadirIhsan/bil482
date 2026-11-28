using FluentAssertions;
using IndustryApp.Domain.Common;
using IndustryApp.Domain.Events;
using IndustryApp.Domain.Reports;
using IndustryApp.Domain.Reports.States;

namespace IndustryApp.UnitTests.Domain;

/// <summary>
/// PAT-04.1 State: geçiş tablosunun tamamı. Son durumlar (Completed, Cancelled, Expired) hiçbir işlemi kabul etmez;
/// Open ve OfferSelected yalnızca izin verdikleri geçişleri yapar (FR-02.4, FR-04.2 – FR-04.5).
/// </summary>
public sealed class ReportStateTransitionTests
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    public static TheoryData<ReportStatus> TerminalStatuses => new() { ReportStatus.Completed, ReportStatus.Cancelled, ReportStatus.Expired };

    [Theory]
    [MemberData(nameof(TerminalStatuses))]
    public void TerminalState_RejectsEveryOperation(ReportStatus status)
    {
        var state = ReportStateFactory.For(status);
        var report = DomainTestData.OpenReport();
        var offer = DomainTestData.OfferFor(report, Guid.NewGuid());
        var now = DomainTestData.Now.AddHours(1);

        state.Status.Should().Be(status);
        state.CanReceiveOffers.Should().BeFalse();
        foreach (var act in new Action[]
                 {
                     () => state.SelectOffer(report, offer, now),
                     () => state.UndoSelection(report, now, Window),
                     () => state.Complete(report, now),
                     () => state.Cancel(report, now),
                     () => state.Expire(report, now)
                 })
            act.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.ReportInvalidState);
    }

    [Fact]
    public void Open_Cancel_MovesToCancelled_AndRaisesEvent()
    {
        var report = DomainTestData.OpenReport();

        report.Cancel(DomainTestData.Now.AddHours(1));

        report.Status.Should().Be(ReportStatus.Cancelled);
        report.CanReceiveOffers.Should().BeFalse();
        report.DomainEvents.OfType<ReportCancelledEvent>().Should().ContainSingle();
    }

    [Fact]
    public void Open_Expire_MovesToExpired_AndRaisesEvent()
    {
        var report = DomainTestData.OpenReport();

        report.Expire(DomainTestData.Now.AddHours(73));

        report.Status.Should().Be(ReportStatus.Expired);
        report.DomainEvents.OfType<ReportExpiredEvent>().Should().ContainSingle();
    }

    [Fact]
    public void Open_CompleteOrUndo_Throws()
    {
        var report = DomainTestData.OpenReport();
        var now = DomainTestData.Now.AddHours(1);

        ((Action)(() => report.MarkCompleted(now))).Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.ReportInvalidState);
        ((Action)(() => report.UndoSelection(now, Window))).Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.ReportInvalidState);
    }

    [Fact]
    public void OfferSelected_CancelAllowed_ExpireAndSecondSelectRejected()
    {
        var report = DomainTestData.OpenReport();
        var first = DomainTestData.OfferFor(report, Guid.NewGuid());
        var second = DomainTestData.OfferFor(report, Guid.NewGuid());
        var now = DomainTestData.Now.AddHours(1);
        report.SelectOffer(first, now);

        ((Action)(() => report.Expire(now.AddHours(80)))).Should().Throw<DomainException>();
        ((Action)(() => ReportStateFactory.For(ReportStatus.OfferSelected).SelectOffer(report, second, now)))
            .Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.ReportInvalidState);

        report.Cancel(now.AddMinutes(1));
        report.Status.Should().Be(ReportStatus.Cancelled);
    }

    [Fact]
    public void OfferSelected_UndoAfterWindow_ThrowsUndoWindowExpired()
    {
        var report = DomainTestData.OpenReport();
        var now = DomainTestData.Now.AddHours(1);
        report.SelectOffer(DomainTestData.OfferFor(report, Guid.NewGuid()), now);

        ((Action)(() => report.UndoSelection(now.AddMinutes(11), Window)))
            .Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.UndoWindowExpired);
        report.Status.Should().Be(ReportStatus.OfferSelected);
    }
}
