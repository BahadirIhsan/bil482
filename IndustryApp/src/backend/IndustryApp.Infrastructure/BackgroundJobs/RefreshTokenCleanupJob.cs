using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Common.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IndustryApp.Infrastructure.BackgroundJobs;

/// <summary>
/// Bakım işi (rehber 4.4, SDD 5.2): Maintenance:RefreshTokenCleanupIntervalHours aralığıyla (varsayılan günde bir)
/// süresi dolmuş ve 30 günden eski iptal edilmiş refresh token'ları siler. Bir turdaki hata loglanır, sonraki tur çalışır.
/// </summary>
public sealed class RefreshTokenCleanupJob(
    IServiceScopeFactory scopes,
    IOptions<MaintenanceOptions> options,
    IDateTimeProvider clock,
    ILogger<RefreshTokenCleanupJob> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(options.Value.RefreshTokenCleanupIntervalHours));
        do
        {
            try
            {
                var deleted = await RunOnceAsync(stoppingToken);
                if (deleted > 0)
                    log.LogInformation("{Count} eski refresh token silindi", deleted);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Refresh token temizliği başarısız");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    public async Task<int> RunOnceAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var tokens = scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();
        var now = clock.UtcNow;
        return await tokens.DeleteStaleAsync(now, now.AddDays(-options.Value.RevokedTokenRetentionDays), ct);
    }
}
