using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Common.Options;
using IndustryApp.Domain.Notifications;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace IndustryApp.Infrastructure.Notifications;

// [UC-03][PAT-03.5] Adapter (bildirim kanalları)
// Niyet:   MailKit'in SMTP API'sini uygulamanın INotificationChannel arayüzüne uyarlar.
// Neden:   NotificationService doğrudan MailKit kullansaydı SMTP ayrıntıları (bağlantı, STARTTLS, MIME) iş koduna sızardı
//          ve sağlayıcı değişimi servisi değiştirirdi.
// Kazanım: NotificationService protokolü bilmez; yeni kanal (gerçek SMS sağlayıcısı vb.) = bir yeni sınıf.
// Metrik:  Yeni sağlayıcı eklemek 1 sınıf gerektirir; teslim kayıtları TC-03.2.1 ile doğrulanır.
/// <summary>
/// E-posta kanalı (FR-03.2). Gönderim hatasını istisna olarak fırlatır; yeniden deneme, zaman aşımı ve devre kesici
/// ResilientNotificationChannel'dadır (PAT-03.6). Alıcı adresi yoksa gönderim atlanır (Skipped).
/// </summary>
public sealed class SmtpEmailChannel(IOptions<EmailOptions> options) : INotificationChannel
{
    public NotificationChannelType Channel => NotificationChannelType.Email;

    public async Task<IDeliveryResult> SendAsync(INotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.RecipientEmail))
            return DeliveryResult.Skipped("Alıcının e-posta adresi yok.");

        var o = options.Value;
        var link = $"{(o.AppBaseUrl ?? string.Empty).TrimEnd('/')}{message.Link ?? "/notifications"}";

        using var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(o.FromName, o.FromAddress));
        mime.To.Add(MailboxAddress.Parse(message.RecipientEmail));
        mime.Subject = $"IndustryApp · {message.Title}";
        mime.Body = new BodyBuilder
        {
            HtmlBody = EmailTemplateRenderer.Render(message.Type, message.Title, message.Body, link),
            TextBody = $"{message.Title}\n\n{message.Body}\n\n{link}"
        }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(o.Host, o.Port, o.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, ct);
        if (!string.IsNullOrEmpty(o.User))
            await client.AuthenticateAsync(o.User, o.Password ?? string.Empty, ct);
        await client.SendAsync(mime, ct);
        await client.DisconnectAsync(true, ct);

        return DeliveryResult.Sent();
    }
}
