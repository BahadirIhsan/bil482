using System.Net;
using System.Net.Sockets;
using System.Text;
using FluentAssertions;
using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Common.Options;
using IndustryApp.Domain.Notifications;
using IndustryApp.Infrastructure.Notifications;
using NSubstitute;

namespace IndustryApp.UnitTests.Infrastructure;

/// <summary>
/// PAT-03.5 Adapter · e-posta kanalı. MailKit, testte açılan küçük bir sahte SMTP sunucusuyla gerçekten konuşur;
/// gönderilen MIME iletisinde alıcı, konu, şablon ve bağlantı doğrulanır. Gerçek ağ veya posta sunucusu gerekmez.
/// </summary>
public sealed class SmtpEmailChannelTests
{
    private static INotificationMessage Message(string? email)
    {
        var m = Substitute.For<INotificationMessage>();
        m.NotificationId.Returns(Guid.NewGuid());
        m.Type.Returns(NotificationType.NewJob);
        m.Title.Returns("Yeni iş");
        m.Body.Returns("Bölgenizde yeni bir kaza raporu var.");
        m.Link.Returns("/mechanic/jobs/42");
        m.RecipientEmail.Returns(email);
        return m;
    }

    private static SmtpEmailChannel Channel(int port) => new(Microsoft.Extensions.Options.Options.Create(new EmailOptions
    {
        Host = "127.0.0.1", Port = port, UseStartTls = false, FromAddress = "bildirim@industryapp.test", FromName = "IndustryApp",
        AppBaseUrl = "https://industryapp.test"
    }));

    [Fact]
    public async Task Send_DeliversRenderedTemplateToRecipient()
    {
        using var server = new FakeSmtpServer();
        var serving = server.ReceiveOneAsync();

        var result = await Channel(server.Port).SendAsync(Message("usta@test.local"), CancellationToken.None);
        var (rcpt, data) = await serving;

        result.Status.Should().Be(NotificationDeliveryStatus.Sent);
        rcpt.Should().Contain("usta@test.local");
        data.Should().Contain("Subject:").And.Contain("https://industryapp.test/mechanic/jobs/42").And.Contain("text/html");
    }

    [Fact]
    public async Task Send_NoRecipient_ReturnsSkippedWithoutConnecting()
    {
        var result = await Channel(1).SendAsync(Message(null), CancellationToken.None);

        result.Status.Should().Be(NotificationDeliveryStatus.Skipped);
    }

    [Fact]
    public async Task Send_ServerDown_Throws_SoResilienceLayerCanRetry()
    {
        var port = FakeSmtpServer.FreePort();

        var act = () => Channel(port).SendAsync(Message("usta@test.local"), CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
    }

    /// <summary>Tek bağlantı kabul eden, temel SMTP komutlarına (EHLO, MAIL, RCPT, DATA, QUIT) yanıt veren sunucu.</summary>
    private sealed class FakeSmtpServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        public FakeSmtpServer() => _listener.Start();

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public static int FreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            var port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }

        public async Task<(string Rcpt, string Data)> ReceiveOneAsync()
        {
            using var client = await _listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII);
            await using var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
            var rcpt = new StringBuilder();
            var data = new StringBuilder();

            await writer.WriteLineAsync("220 fake ESMTP");
            while (await reader.ReadLineAsync() is { } line)
            {
                var cmd = line.ToUpperInvariant();
                if (cmd.StartsWith("EHLO") || cmd.StartsWith("HELO"))
                    await writer.WriteLineAsync("250 fake");
                else if (cmd.StartsWith("MAIL FROM"))
                    await writer.WriteLineAsync("250 OK");
                else if (cmd.StartsWith("RCPT TO"))
                {
                    rcpt.Append(line);
                    await writer.WriteLineAsync("250 OK");
                }
                else if (cmd == "DATA")
                {
                    await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                    while (await reader.ReadLineAsync() is { } body && body != ".")
                        data.AppendLine(body);
                    await writer.WriteLineAsync("250 OK queued");
                }
                else if (cmd == "QUIT")
                {
                    await writer.WriteLineAsync("221 Bye");
                    break;
                }
                else
                    await writer.WriteLineAsync("250 OK");
            }

            return (rcpt.ToString(), data.ToString());
        }

        public void Dispose() => _listener.Stop();
    }
}
