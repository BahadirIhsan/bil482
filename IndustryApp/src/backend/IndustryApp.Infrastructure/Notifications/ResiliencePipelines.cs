using System.Net.Sockets;
using IndustryApp.Application.Common.Options;
using MailKit;
using MailKit.Net.Smtp;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

namespace IndustryApp.Infrastructure.Notifications;

/// <summary>
/// Dış kanalların dayanıklılık hattı (PAT-03.6): Retry (üstel, jitter) → Circuit Breaker (hata oranı) → Timeout
/// (deneme başına). Değerler Resilience:Email ayarından gelir; koda gömülmez.
/// </summary>
public static class ResiliencePipelines
{
    public static ResiliencePipeline CreateEmail(ResiliencePolicyOptions o, TimeProvider? timeProvider = null)
    {
        var builder = new ResiliencePipelineBuilder();
        if (timeProvider is not null)
            builder.TimeProvider = timeProvider;

        if (o.RetryCount > 0)
        {
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = o.RetryCount,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                Delay = TimeSpan.FromSeconds(1),
                // Devre açıkken tekrar denemek anlamsızdır; iptal de yeniden denenmez.
                ShouldHandle = new PredicateBuilder()
                    .Handle<SmtpCommandException>()
                    .Handle<SmtpProtocolException>()
                    .Handle<ServiceNotConnectedException>()
                    .Handle<IOException>()
                    .Handle<SocketException>()
                    .Handle<TimeoutRejectedException>()
            });
        }

        return builder
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = o.FailureRatio,
                MinimumThroughput = o.MinimumThroughput,
                SamplingDuration = TimeSpan.FromSeconds(o.SamplingSeconds),
                BreakDuration = TimeSpan.FromSeconds(o.BreakDurationSeconds),
                ShouldHandle = new PredicateBuilder().Handle<Exception>(ex => ex is not OperationCanceledException)
            })
            .AddTimeout(TimeSpan.FromSeconds(o.TimeoutSeconds))
            .Build();
    }
}
