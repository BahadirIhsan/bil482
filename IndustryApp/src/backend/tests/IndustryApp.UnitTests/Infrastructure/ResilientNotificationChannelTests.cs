using FluentAssertions;
using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Common.Options;
using IndustryApp.Domain.Notifications;
using IndustryApp.Infrastructure.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace IndustryApp.UnitTests.Infrastructure;

/// <summary>PAT-03.6 Circuit Breaker + Retry: sağlayıcı çöktüğünde çağrılar beklemeden CircuitOpen olarak kaydedilir.</summary>
public sealed class ResilientNotificationChannelTests
{
    private static readonly ResiliencePolicyOptions NoRetry = new()
    {
        RetryCount = 0, FailureRatio = 0.5, MinimumThroughput = 5, SamplingSeconds = 30, BreakDurationSeconds = 60, TimeoutSeconds = 5
    };

    private readonly INotificationChannel _inner = Substitute.For<INotificationChannel>();
    private readonly INotificationMessage _message = Substitute.For<INotificationMessage>();

    public ResilientNotificationChannelTests() => _inner.Channel.Returns(NotificationChannelType.Email);

    private ResilientNotificationChannel Channel(ResiliencePolicyOptions options) =>
        new(_inner, ResiliencePipelines.CreateEmail(options), NullLogger<ResilientNotificationChannel>.Instance);

    /// <summary>TC-03.5.1 · Sahte kanal hep hata verir; 5 başarısız denemeden sonra devre açılır ve iç kanal hiç çağrılmaz.</summary>
    [Fact]
    public async Task ResilientChannel_OpensCircuitAfterFailures()
    {
        _inner.SendAsync(default!, default).ThrowsAsyncForAnyArgs(new IOException("SMTP bağlantısı reddedildi"));
        var channel = Channel(NoRetry);

        var results = new List<IDeliveryResult>();
        for (var i = 0; i < 8; i++)
            results.Add(await channel.SendAsync(_message, CancellationToken.None));

        results.Take(5).Should().OnlyContain(r => r.Status == NotificationDeliveryStatus.Failed);
        results.Skip(5).Should().OnlyContain(r => r.Status == NotificationDeliveryStatus.CircuitOpen);
        await _inner.ReceivedWithAnyArgs(5).SendAsync(default!, default);
    }

    [Fact]
    public async Task TransientFailure_IsRetried_AndAttemptsAreRecorded()
    {
        var calls = 0;
        var ok = Substitute.For<IDeliveryResult>();
        ok.Status.Returns(NotificationDeliveryStatus.Sent);
        _inner.SendAsync(default!, default).ReturnsForAnyArgs(_ => ++calls == 1 ? throw new IOException("geçici") : Task.FromResult(ok));
        var channel = Channel(new ResiliencePolicyOptions
        {
            RetryCount = 2, FailureRatio = 0.5, MinimumThroughput = 5, SamplingSeconds = 30, BreakDurationSeconds = 60, TimeoutSeconds = 5
        });

        var result = await channel.SendAsync(_message, CancellationToken.None);

        result.Status.Should().Be(NotificationDeliveryStatus.Sent);
        result.AttemptCount.Should().Be(2);
    }

    [Fact]
    public async Task SmsChannel_MasksPhone_AndReturnsSkipped()
    {
        _message.RecipientPhone.Returns("05321234567");

        var result = await new LoggingSmsChannel(NullLogger<LoggingSmsChannel>.Instance).SendAsync(_message, CancellationToken.None);

        result.Status.Should().Be(NotificationDeliveryStatus.Skipped);
        LoggingSmsChannel.Mask("05321234567").Should().Be("05******67");
    }

    [Fact]
    public void EmailTemplate_EncodesValues_AndFallsBackToDefault()
    {
        var html = EmailTemplateRenderer.Render("UNKNOWN_TYPE", "Başlık <b>", "Gövde & metin", "https://x/notifications");

        html.Should().Contain("Başlık &lt;b&gt;").And.Contain("Gövde &amp; metin").And.Contain("https://x/notifications");
        EmailTemplateRenderer.Render("NEW_JOB", "Yeni iş", "M", "/l").Should().Contain("teklif ver");
    }
}
