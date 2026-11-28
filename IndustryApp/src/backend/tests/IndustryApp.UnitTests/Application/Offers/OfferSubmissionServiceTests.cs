using FluentAssertions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Offers;
using IndustryApp.Application.Offers.Contracts;
using IndustryApp.Application.Offers.Sorting;
using IndustryApp.Domain.Common;
using IndustryApp.Domain.Events;
using IndustryApp.Domain.Offers;
using IndustryApp.Domain.Reports;
using IndustryApp.UnitTests.Domain;
using NSubstitute;

namespace IndustryApp.UnitTests.Application.Offers;

/// <summary>
/// UC-03 · FR-03.3 · Teklif verme, güncelleme ve geri çekme: yalnızca eşleşmiş usta, rapor başına tek teklif,
/// fiyat Decorator zinciriyle kurulur (PAT-03.4), geri çekme yalnızca Pending teklifte.
/// </summary>
public sealed class OfferSubmissionServiceTests
{
    private readonly ServiceTestContext _ctx = new();
    private readonly IOfferRepository _offers = Substitute.For<IOfferRepository>();
    private readonly IReportMatchRepository _matches = Substitute.For<IReportMatchRepository>();
    private readonly OfferService _service;

    public OfferSubmissionServiceTests()
    {
        _service = new OfferService(
            _ctx.Reports,
            _offers,
            _matches,
            [new PriceAscendingSort()],
            _ctx.UnitOfWork,
            _ctx.CurrentUser,
            _ctx.Clock);
    }

    // TC-03.3.2
    [Fact]
    public async Task SubmitOffer_NotMatched_ReturnsForbidden()
    {
        var report = DomainTestData.OpenReport();
        _ctx.Returns(report);

        var result = await _service.SubmitAsync(Request(report.Id), CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.NotMatched);
        await _offers.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _ctx.UnitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    // TC-03.3.3
    [Fact]
    public async Task SubmitOffer_Twice_ReturnsOfferAlreadyExists()
    {
        var report = MatchedReport();
        var first = await _service.SubmitAsync(Request(report.Id), CancellationToken.None);

        var second = await _service.SubmitAsync(Request(report.Id), CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.Error!.Code.Should().Be(ErrorCodes.OfferAlreadyExists);
        report.Offers.Should().ContainSingle();
    }

    [Fact]
    public async Task SubmitOffer_Matched_BuildsPriceChainAndRaisesEvent()
    {
        var report = MatchedReport();
        var request = Request(
            report.Id,
            new PriceItemInput(PriceItemType.Labor, "İşçilik", 2000m),
            new PriceItemInput(PriceItemType.Parts, "Tampon", 1500m),
            new PriceItemInput(PriceItemType.Paint, null, 800m));

        var result = await _service.SubmitAsync(request, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalPrice.Should().Be(4300m);
        result.Value.Status.Should().Be(OfferStatus.Pending);
        result.Value.PriceItems.Select(p => p.ItemType).Should()
            .Equal(PriceItemType.Labor, PriceItemType.Parts, PriceItemType.Paint);
        await _offers.Received(1).AddAsync(Arg.Is<Offer>(o => o.MechanicId == _ctx.UserId), Arg.Any<CancellationToken>());
        await _ctx.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        var offer = report.Offers.Single();
        offer.DomainEvents.Should().ContainSingle(e => e is OfferSubmittedEvent);
    }

    [Fact]
    public async Task SubmitOffer_WithoutLabor_ReturnsValidationError()
    {
        var report = MatchedReport();

        var result = await _service.SubmitAsync(
            Request(report.Id, new PriceItemInput(PriceItemType.Parts, "Tampon", 1500m)), CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.OfferLaborRequired);
        report.Offers.Should().BeEmpty();
    }

    [Fact]
    public async Task SubmitOffer_ReportNotOpen_ReturnsConflict()
    {
        var report = MatchedReport();
        report.Cancel(_ctx.Now);

        var result = await _service.SubmitAsync(Request(report.Id), CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.ReportInvalidState);
    }

    // TC-03.3.4
    [Fact]
    public async Task WithdrawOffer_Pending_BecomesWithdrawn()
    {
        var report = MatchedReport();
        var offer = OfferOf(report);

        var result = await _service.WithdrawAsync(offer.Id, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        offer.Status.Should().Be(OfferStatus.Withdrawn);
        offer.DomainEvents.Should().Contain(e => e is OfferWithdrawnEvent);
        await _ctx.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WithdrawOffer_OtherMechanicsOffer_ReturnsNotFound()
    {
        var report = MatchedReport();
        var offer = OfferOf(report);
        _ctx.UserId = Guid.NewGuid();

        var result = await _service.WithdrawAsync(offer.Id, CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.OfferNotFound);
        offer.Status.Should().Be(OfferStatus.Pending);
    }

    [Fact]
    public async Task UpdateOffer_Pending_ReplacesPriceItems()
    {
        var report = MatchedReport();
        var offer = OfferOf(report);

        var result = await _service.UpdateAsync(
            new UpdateRequest(
                offer.Id,
                5,
                "Parça dahil",
                [new PriceItemInput(PriceItemType.Labor, "İşçilik", 1000m), new PriceItemInput(PriceItemType.Warranty, null, 250m)]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        offer.TotalPrice.Should().Be(1250m);
        offer.EstimatedDays.Should().Be(5);
        offer.PriceItems.Should().HaveCount(2);
        offer.DomainEvents.Should().Contain(e => e is OfferUpdatedEvent);
    }

    [Fact]
    public async Task GetMyOffer_NotMatchedAndNoOffer_ReturnsForbidden()
    {
        var result = await _service.GetMyOfferForReportAsync(Guid.NewGuid(), CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.NotMatched);
    }

    /// <summary>Açık rapor; geçerli kullanıcı (usta) bu raporla eşleşmiş.</summary>
    private AccidentReport MatchedReport()
    {
        var report = DomainTestData.OpenReport();
        report.RecordMatches("CITY", [(_ctx.UserId, null)], DomainTestData.Now);
        _ctx.Returns(report);
        _ctx.Reports.GetAsync(report.Id, Arg.Any<CancellationToken>()).Returns(report);
        _matches.IsMatchedAsync(report.Id, _ctx.UserId, Arg.Any<CancellationToken>()).Returns(true);
        return report;
    }

    /// <summary>Geçerli ustanın rapordaki bekleyen teklifi; repository'den id ile döner.</summary>
    private Offer OfferOf(AccidentReport report)
    {
        var offer = DomainTestData.OfferFor(report, _ctx.UserId);
        _offers.GetAsync(offer.Id, Arg.Any<CancellationToken>()).Returns(offer);
        return offer;
    }

    private static Submit Request(Guid reportId, params PriceItemInput[] items) =>
        new(reportId, 3, null, items.Length > 0 ? items : [new PriceItemInput(PriceItemType.Labor, "İşçilik", 3000m)]);

    private sealed record Submit(Guid ReportId, short EstimatedDays, string? Note, IReadOnlyList<PriceItemInput>? PriceItems)
        : ISubmitOfferRequest;

    private sealed record UpdateRequest(Guid OfferId, short EstimatedDays, string? Note, IReadOnlyList<PriceItemInput>? PriceItems)
        : IUpdateOfferRequest
    {
        public Guid ReportId => Guid.Empty;
    }
}
