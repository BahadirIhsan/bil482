using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Notifications.Contracts;
using IndustryApp.Domain.Events;
using IndustryApp.Domain.Notifications;

namespace IndustryApp.Application.Notifications.Handlers;

/// <summary>
/// UC-03 · Yeni teklif (PAT-03.1): rapor sahibine NEW_OFFER. Teklif servisi bu handler'ı bilmez; commit sonrası
/// kuyruktan çalışır, ustanın HTTP yanıtını bekletmez. Bildirimde ustanın adı veya fiyat yoktur; müşteri teklifleri
/// rapor ekranında görür.
/// </summary>
public sealed class OfferSubmittedNotificationHandler(INotificationService notifications) : IEventHandler<OfferSubmittedEvent>
{
    public Task HandleAsync(OfferSubmittedEvent e, CancellationToken ct) =>
        notifications.NotifyAsync(new NotifyRequest(
            e.CustomerId,
            NotificationType.NewOffer,
            "Yeni teklif geldi",
            "Raporunuza yeni bir teklif verildi. Teklifleri rapor ekranında karşılaştırabilirsiniz.",
            new { reportId = e.ReportId, offerId = e.OfferId }), ct);
}
