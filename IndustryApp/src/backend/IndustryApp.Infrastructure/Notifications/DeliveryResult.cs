using IndustryApp.Application.Abstractions;
using IndustryApp.Domain.Notifications;

namespace IndustryApp.Infrastructure.Notifications;

/// <summary>Kanal gönderim sonucu; NotificationService bunu notification_deliveries'e yazar.</summary>
public sealed record DeliveryResult(NotificationDeliveryStatus Status, int AttemptCount, string? Error) : IDeliveryResult
{
    public static DeliveryResult Sent(int attempts = 1) => new(NotificationDeliveryStatus.Sent, attempts, null);

    public static DeliveryResult Failed(string error, int attempts = 1) => new(NotificationDeliveryStatus.Failed, attempts, error);

    public static DeliveryResult CircuitOpen() => new(NotificationDeliveryStatus.CircuitOpen, 1, "Devre açık; gönderim denenmedi.");

    public static DeliveryResult Skipped(string reason) => new(NotificationDeliveryStatus.Skipped, 1, reason);

    public DeliveryResult WithAttempts(int attempts) => this with { AttemptCount = Math.Max(1, attempts) };
}
