using System.Text.Json;
using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Common;
using IndustryApp.Application.Notifications.Contracts;
using IndustryApp.Domain.Notifications;
using Microsoft.Extensions.Logging;

namespace IndustryApp.Application.Notifications;

/// <summary>
/// T-9.3 bildirim hattı: 1) notifications kaydı (kullanıcı çevrimdışıyken de kaybolmaz), 2) notification.created
/// anlık yayını, 3) istenen ek kanallar (e-posta, SMS; PAT-03.5 adaptörleri), 4) her kanalın sonucu
/// notification_deliveries'e (Sent, Failed, CircuitOpen, Skipped). Uygulama içi bildirim her zaman ek kanallardan önce
/// gider; e-posta sağlayıcısı çökse de kullanıcı pop-up'ı bekletmez (FR-03.5). Telefon ve e-posta asla loglanmaz.
/// </summary>
public sealed class NotificationService(
    INotificationRepository notifications,
    IRealtimePublisher realtime,
    IEnumerable<INotificationChannel> channels,
    IIdentityService identity,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ILogger<NotificationService> log) : INotificationService
{
    private const int MaxPageSize = 50;
    private static readonly JsonSerializerOptions PayloadJson = new(JsonSerializerDefaults.Web);

    public async Task NotifyAsync(INotifyRequest request, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var payloadJson = request.Payload is null ? null : JsonSerializer.Serialize(request.Payload, PayloadJson);
        var notification = Notification.Create(request.UserId, request.Type, request.Title, request.Body, payloadJson, now);

        await notifications.AddAsync(notification, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var inApp = NotificationDeliveryStatus.Sent;
        string? inAppError = null;
        try
        {
            await realtime.PublishToUserAsync(
                request.UserId,
                RealtimeEvents.NotificationCreated,
                new NotificationCreatedPayload(notification.Id, notification.Type, notification.Title, notification.Body, payloadJson, now),
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Kayıt zaten yazıldı; kullanıcı listeyi açınca görür.
            inApp = NotificationDeliveryStatus.Failed;
            inAppError = ex.Message;
            log.LogWarning(ex, "{Type} bildirimi anlık gönderilemedi ({NotificationId})", request.Type, notification.Id);
        }

        await notifications.AddDeliveryAsync(
            NotificationDelivery.Create(notification.Id, NotificationChannelType.InApp, inApp, 1, inAppError, now), ct);

        var extraChannels = request.Channels.Where(c => c != NotificationChannelType.InApp).Distinct().ToList();
        var contact = extraChannels.Count > 0 ? await identity.GetContactAsync(request.UserId, ct) : null;
        var message = new Message(notification, contact?.Email, contact?.Phone, LinkFor(request.Type, request.Payload));

        foreach (var channelType in extraChannels)
        {
            var channel = channels.FirstOrDefault(c => c.Channel == channelType);
            if (channel is null)
            {
                await notifications.AddDeliveryAsync(
                    NotificationDelivery.Create(notification.Id, channelType, NotificationDeliveryStatus.Skipped, 1, "Kanal yapılandırılmadı.", now), ct);
                continue;
            }

            var (status, attempts, error) = await SendSafelyAsync(channel, message, ct);
            await notifications.AddDeliveryAsync(
                NotificationDelivery.Create(notification.Id, channelType, status, attempts, error, now), ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<Result<PagedResult<NotificationResponse>>> ListMineAsync(IPagedQuery query, CancellationToken ct)
    {
        var paging = new Paging(Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, MaxPageSize));
        return await notifications.ListByUserAsync(currentUser.UserId, paging, ct);
    }

    public Task<int> GetUnreadCountAsync(CancellationToken ct) =>
        notifications.CountUnreadAsync(currentUser.UserId, ct);

    public async Task<Result> MarkReadAsync(Guid notificationId, CancellationToken ct)
    {
        if (!await notifications.MarkReadAsync(currentUser.UserId, notificationId, clock.UtcNow, ct))
            return Errors.Notifications.NotFound; // başkasının bildirimi de bulunamadı sayılır

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> MarkAllReadAsync(CancellationToken ct)
    {
        if (await notifications.MarkAllReadAsync(currentUser.UserId, clock.UtcNow, ct) > 0)
            await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    /// <summary>
    /// Kanal adaptörü normalde sonucu döner (dayanıklılık katmanı hataları yakalar); yine de bir adaptör istisna atarsa
    /// diğer kanallar ve teslim kayıtları etkilenmez.
    /// </summary>
    private async Task<(NotificationDeliveryStatus Status, int Attempts, string? Error)> SendSafelyAsync(
        INotificationChannel channel, INotificationMessage message, CancellationToken ct)
    {
        try
        {
            var result = await channel.SendAsync(message, ct);
            return (result.Status, result.AttemptCount, result.Error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "{Channel} kanalı {Type} bildirimini gönderemedi ({NotificationId})", channel.Channel, message.Type, message.NotificationId);
            return (NotificationDeliveryStatus.Failed, 1, ex.Message);
        }
    }

    /// <summary>E-postadaki "Uygulamada aç" bağlantısının uygulama içi yolu; frontend notificationLink.ts ile aynı kurallar.</summary>
    private static string LinkFor(string type, object? payload)
    {
        var reportId = payload?.GetType().GetProperty("reportId")?.GetValue(payload) as Guid?;
        return type switch
        {
            NotificationType.NewJob when reportId is not null => $"/mechanic/jobs/{reportId}",
            NotificationType.MechanicApproved => "/mechanic",
            NotificationType.MechanicRejected => "/mechanic/pending",
            _ => "/notifications"
        };
    }

    private sealed record Paging(int Page, int PageSize) : IPagedQuery;

    private sealed record Message(Notification Source, string? RecipientEmail, string? RecipientPhone, string? Link) : INotificationMessage
    {
        public Guid NotificationId => Source.Id;

        public Guid UserId => Source.UserId;

        public string Type => Source.Type;

        public string Title => Source.Title;

        public string Body => Source.Body;
    }
}
