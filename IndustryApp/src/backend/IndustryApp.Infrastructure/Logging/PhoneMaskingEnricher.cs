using Serilog.Core;
using Serilog.Events;

namespace IndustryApp.Infrastructure.Logging;

/// <summary>
/// Log maskeleme (NFR-S6, rehber 4.5): adında "phone" geçen özellikler 05******67 biçiminde maskelenir; adında
/// "password" veya "token" geçenler log olayından çıkarılır. Kod zaten bu değerleri loglamaz; enricher, yanlışlıkla
/// eklenen bir log satırına karşı ikinci güvencedir.
/// </summary>
public sealed class PhoneMaskingEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        foreach (var (name, value) in logEvent.Properties.ToList())
        {
            if (IsSecret(name))
            {
                logEvent.RemovePropertyIfPresent(name);
                continue;
            }

            if (name.Contains("phone", StringComparison.OrdinalIgnoreCase) && name != "MaskedPhone"
                && value is ScalarValue { Value: string phone })
                logEvent.AddOrUpdateProperty(new LogEventProperty(name, new ScalarValue(Mask(phone))));
        }
    }

    public static string Mask(string phone) => PhoneMask.Apply(phone);

    private static bool IsSecret(string name) =>
        name.Contains("password", StringComparison.OrdinalIgnoreCase)
        || name.Contains("token", StringComparison.OrdinalIgnoreCase);
}
