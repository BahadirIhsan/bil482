using FluentAssertions;
using IndustryApp.Infrastructure.Logging;
using Serilog.Events;
using Serilog.Parsing;

namespace IndustryApp.UnitTests.Infrastructure;

/// <summary>NFR-S6 log maskeleme: telefon maskelenir, şifre ve token alanları loga girmez.</summary>
public sealed class PhoneMaskingEnricherTests
{
    [Fact]
    public void Enrich_MasksPhone_RemovesSecrets_KeepsOthers()
    {
        var logEvent = new LogEvent(
            DateTimeOffset.UtcNow, LogEventLevel.Information, null, new MessageTemplateParser().Parse("test"),
            [
                new LogEventProperty("Phone", new ScalarValue("05321234567")),
                new LogEventProperty("Password", new ScalarValue("gizli123")),
                new LogEventProperty("RefreshToken", new ScalarValue("abc")),
                new LogEventProperty("ReportId", new ScalarValue("r-1"))
            ]);

        new PhoneMaskingEnricher().Enrich(logEvent, null!);

        logEvent.Properties["Phone"].ToString().Should().Be("\"05******67\"");
        logEvent.Properties.Should().NotContainKey("Password").And.NotContainKey("RefreshToken");
        logEvent.Properties["ReportId"].ToString().Should().Be("\"r-1\"");
    }
}
