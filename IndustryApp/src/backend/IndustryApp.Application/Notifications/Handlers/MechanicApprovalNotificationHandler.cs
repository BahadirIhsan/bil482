using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Notifications.Contracts;
using IndustryApp.Domain.Events;
using IndustryApp.Domain.Notifications;

namespace IndustryApp.Application.Notifications.Handlers;

/// <summary>
/// YA-01 · Usta onayı veya reddi (PAT-03.1): ustaya uygulama içi ve e-posta bildirimi. E-posta kanalı adaptörün
/// arkasındadır (PAT-03.5); kanal kapalı veya devre açıksa uygulama içi bildirim yine gider. Onay bildirimi gelince
/// frontend token'ı hemen yeniler, böylece usta iş ekranlarına beklemeden erişir.
/// </summary>
public sealed class MechanicApprovalNotificationHandler(INotificationService notifications)
    : IEventHandler<MechanicApprovedEvent>,
      IEventHandler<MechanicRejectedEvent>
{
    private static readonly IReadOnlyCollection<NotificationChannelType> WithEmail = [NotificationChannelType.Email];

    public Task HandleAsync(MechanicApprovedEvent e, CancellationToken ct) =>
        notifications.NotifyAsync(new NotifyRequest(
            e.MechanicId,
            NotificationType.MechanicApproved,
            "Hesabınız onaylandı",
            "Usta hesabınız onaylandı. Artık size uygun işleri görüp teklif verebilirsiniz.",
            null,
            WithEmail), ct);

    public Task HandleAsync(MechanicRejectedEvent e, CancellationToken ct) =>
        notifications.NotifyAsync(new NotifyRequest(
            e.MechanicId,
            NotificationType.MechanicRejected,
            "Hesabınız onaylanmadı",
            $"Usta başvurunuz onaylanmadı. Gerekçe: {e.Reason}",
            new { reason = e.Reason },
            WithEmail), ct);
}
