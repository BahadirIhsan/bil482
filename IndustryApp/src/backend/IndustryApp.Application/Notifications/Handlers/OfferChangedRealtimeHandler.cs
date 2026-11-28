using IndustryApp.Application.Abstractions;
using IndustryApp.Domain.Events;

namespace IndustryApp.Application.Notifications.Handlers;

/// <summary>offer.created / offer.updated / offer.withdrawn yükü (T-12). İstemci bu raporun teklif sorgusunu yeniler.</summary>
public sealed record OfferChangedPayload(Guid ReportId, Guid OfferId);

/// <summary>
/// UC-03 · Teklif verildiğinde, güncellendiğinde veya geri çekildiğinde yalnızca rapor sahibine anlık olay gönderir;
/// müşterinin açık ekranı sayfa yenilenmeden güncellenir. Diğer ustalara hiçbir teklif olayı gitmez (K-06).
/// Yük yalnızca kimlikleri taşır; asıl veri her zaman REST'ten (endpoint 27) okunur.
/// </summary>
public sealed class OfferChangedRealtimeHandler(IRealtimePublisher realtime)
    : IEventHandler<OfferSubmittedEvent>,
      IEventHandler<OfferUpdatedEvent>,
      IEventHandler<OfferWithdrawnEvent>
{
    public Task HandleAsync(OfferSubmittedEvent e, CancellationToken ct) =>
        realtime.PublishToUserAsync(e.CustomerId, RealtimeEvents.OfferCreated, new OfferChangedPayload(e.ReportId, e.OfferId), ct);

    public Task HandleAsync(OfferUpdatedEvent e, CancellationToken ct) =>
        realtime.PublishToUserAsync(e.CustomerId, RealtimeEvents.OfferUpdated, new OfferChangedPayload(e.ReportId, e.OfferId), ct);

    public Task HandleAsync(OfferWithdrawnEvent e, CancellationToken ct) =>
        realtime.PublishToUserAsync(e.CustomerId, RealtimeEvents.OfferWithdrawn, new OfferChangedPayload(e.ReportId, e.OfferId), ct);
}
