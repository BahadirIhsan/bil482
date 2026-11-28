using IndustryApp.Application.Abstractions;
using IndustryApp.Domain.Notifications;
using IndustryApp.Infrastructure.Logging;
using Microsoft.Extensions.Logging;

namespace IndustryApp.Infrastructure.Notifications;

/// <summary>
/// [UC-03][PAT-03.5] Adapter · SMS kanalı. Sözleşmeli SMS sağlayıcısı olmadığı için mesajı telefon numarası maskeli
/// (05******67) loglar ve Skipped döner. Gerçek sağlayıcı geldiğinde yalnızca bu sınıfın yerine yenisi kaydedilir.
/// </summary>
public sealed class LoggingSmsChannel(ILogger<LoggingSmsChannel> log) : INotificationChannel
{
    public NotificationChannelType Channel => NotificationChannelType.Sms;

    public Task<IDeliveryResult> SendAsync(INotificationMessage message, CancellationToken ct)
    {
        log.LogInformation("SMS sağlayıcısı yok; {Type} bildirimi gönderilmedi ({MaskedPhone})", message.Type, Mask(message.RecipientPhone));
        return Task.FromResult<IDeliveryResult>(DeliveryResult.Skipped("SMS sağlayıcısı yapılandırılmadı."));
    }

    /// <summary>05321234567 → 05******67 (sabit 6 yıldız, uzunluk da gizlenir); kısa veya boş değer tamamen maskelenir.</summary>
    public static string Mask(string? phone) => PhoneMask.Apply(phone);
}
