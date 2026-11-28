using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Notifications.Contracts;
using IndustryApp.Domain.Events;
using IndustryApp.Domain.Notifications;

namespace IndustryApp.Application.Notifications.Handlers;

/// <summary>
/// UC-03 · Eşleştirme sonucu (PAT-03.1, FR-03.2): eşleşen her ustaya NEW_JOB (uygulama içi + e-posta); kimse
/// eşleşmediyse müşteriye NO_MECHANIC_FOUND (alternatif akış 2a). Uygulama içi bildirim önce gider, e-posta kanalı
/// Circuit Breaker arkasındadır (PAT-03.6); SMTP çökse de pop-up gecikmez (FR-03.5).
/// </summary>
public sealed class MechanicsMatchedNotificationHandler(INotificationService notifications) : IEventHandler<MechanicsMatchedEvent>
{
    private static readonly IReadOnlyCollection<NotificationChannelType> WithEmail = [NotificationChannelType.Email];

    public async Task HandleAsync(MechanicsMatchedEvent e, CancellationToken ct)
    {
        if (e.MechanicIds.Count == 0)
        {
            await notifications.NotifyAsync(new NotifyRequest(
                e.CustomerId,
                NotificationType.NoMechanicFound,
                "Uygun usta bulunamadı",
                "Raporunuz için şu an bölgenizde uygun bir usta bulunamadı. Rapor süresi dolana kadar açık kalır; dilerseniz iptal edebilirsiniz.",
                new { reportId = e.ReportId }), ct);
            return;
        }

        foreach (var mechanicId in e.MechanicIds)
        {
            await notifications.NotifyAsync(new NotifyRequest(
                mechanicId,
                NotificationType.NewJob,
                "Yeni iş",
                "Bölgenizde uzmanlık alanınıza uygun yeni bir kaza raporu var. Detayları görüp teklif verebilirsiniz.",
                new { reportId = e.ReportId },
                WithEmail), ct);
        }
    }
}
