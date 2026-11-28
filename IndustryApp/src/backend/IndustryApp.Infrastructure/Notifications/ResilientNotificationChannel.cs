using IndustryApp.Application.Abstractions;
using IndustryApp.Domain.Notifications;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;

namespace IndustryApp.Infrastructure.Notifications;

// [UC-03][PAT-03.6] Circuit Breaker + Retry
// Niyet:   E-posta kanalını yeniden deneme, deneme başına zaman aşımı ve devre kesiciyle sarar; sağlayıcı çöktüğünde
//          çağrılar beklemeden CircuitOpen olarak kaydedilir.
// Neden:   Yanıt vermeyen SMTP sunucusu her bildirimde saniyelerce bekletir; olay kuyruğu tıkanır ve sonraki uygulama
//          içi bildirimler gecikirdi (NFR-R3).
// Kazanım: Sağlayıcı kapalıyken işlem süresi sabit kalır; uygulama içi bildirim etkilenmez (FR-03.5); kaybolan e-posta
//          notification_deliveries'te CircuitOpen olarak görünür. Yapı Decorator'dır, niyet Circuit Breaker'dır.
// Metrik:  Sağlayıcı kapalıyken MinimumThroughput hatadan sonraki çağrılar CircuitOpen döner; TC-03.5.1 ile doğrulanır.
/// <summary>
/// Singleton kaydedilir (PAT-X.2): devre durumu kanal başına tektir. Scoped olsaydı her istekte yeni devre oluşur ve
/// hiç açılmazdı.
/// </summary>
public sealed class ResilientNotificationChannel(
    INotificationChannel inner,
    ResiliencePipeline pipeline,
    ILogger<ResilientNotificationChannel> log) : INotificationChannel
{
    public NotificationChannelType Channel => inner.Channel;

    public async Task<IDeliveryResult> SendAsync(INotificationMessage message, CancellationToken ct)
    {
        var attempts = 0;
        try
        {
            var result = await pipeline.ExecuteAsync(async token =>
            {
                Interlocked.Increment(ref attempts);
                return await inner.SendAsync(message, token);
            }, ct);
            return new DeliveryResult(result.Status, Math.Max(1, attempts), result.Error);
        }
        catch (BrokenCircuitException)
        {
            log.LogWarning("{Channel} devresi açık, {Type} bildirimi gönderilmedi ({NotificationId})", Channel, message.Type, message.NotificationId);
            return attempts == 0 ? DeliveryResult.CircuitOpen() : DeliveryResult.CircuitOpen().WithAttempts(attempts);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogError(ex, "{Channel} gönderimi {Attempts} denemede başarısız ({NotificationId})", Channel, attempts, message.NotificationId);
            return DeliveryResult.Failed(ex.Message, attempts);
        }
    }
}
