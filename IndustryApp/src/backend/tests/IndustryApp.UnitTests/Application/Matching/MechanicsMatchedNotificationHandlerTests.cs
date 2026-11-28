using FluentAssertions;
using IndustryApp.Application.Notifications;
using IndustryApp.Application.Notifications.Contracts;
using IndustryApp.Application.Notifications.Handlers;
using IndustryApp.Domain.Events;
using IndustryApp.Domain.Notifications;
using IndustryApp.UnitTests.Domain;
using NSubstitute;

namespace IndustryApp.UnitTests.Application.Matching;

/// <summary>FR-03.2: eşleşen ustalara NEW_JOB (uygulama içi + e-posta), kimse yoksa müşteriye NO_MECHANIC_FOUND.</summary>
public sealed class MechanicsMatchedNotificationHandlerTests
{
    private readonly INotificationService _notifications = Substitute.For<INotificationService>();
    private readonly List<INotifyRequest> _requests = new();

    public MechanicsMatchedNotificationHandlerTests() =>
        _notifications.When(n => n.NotifyAsync(Arg.Any<INotifyRequest>(), Arg.Any<CancellationToken>()))
            .Do(call => _requests.Add(call.Arg<INotifyRequest>()));

    [Fact]
    public async Task Matched_EachMechanicGetsNewJobWithEmail()
    {
        var mechanics = new[] { Guid.NewGuid(), Guid.NewGuid() };

        await new MechanicsMatchedNotificationHandler(_notifications).HandleAsync(
            new MechanicsMatchedEvent(Guid.NewGuid(), Guid.NewGuid(), mechanics, DomainTestData.Now), CancellationToken.None);

        _requests.Select(r => r.UserId).Should().Equal(mechanics);
        _requests.Should().OnlyContain(r => r.Type == NotificationType.NewJob && r.Channels.Contains(NotificationChannelType.Email));
    }

    [Fact]
    public async Task NoMechanic_CustomerGetsNoMechanicFound()
    {
        var customerId = Guid.NewGuid();

        await new MechanicsMatchedNotificationHandler(_notifications).HandleAsync(
            new MechanicsMatchedEvent(Guid.NewGuid(), customerId, [], DomainTestData.Now), CancellationToken.None);

        _requests.Should().ContainSingle(r => r.UserId == customerId && r.Type == NotificationType.NoMechanicFound);
    }
}
