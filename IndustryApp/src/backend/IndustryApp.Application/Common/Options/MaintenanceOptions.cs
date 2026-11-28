using System.ComponentModel.DataAnnotations;

namespace IndustryApp.Application.Common.Options;

/// <summary>"Maintenance" bölümü: bakım işlerinin aralıkları ve saklama süreleri (rehber 4.4).</summary>
public sealed class MaintenanceOptions
{
    public const string SectionName = "Maintenance";

    /// <summary>RefreshTokenCleanupJob çalışma aralığı (varsayılan günde bir).</summary>
    [Range(1, 168)]
    public int RefreshTokenCleanupIntervalHours { get; init; } = 24;

    /// <summary>İptal edilmiş refresh token'lar bu kadar gün sonra silinir; süresi dolmuşlar hemen silinir.</summary>
    [Range(1, 365)]
    public int RevokedTokenRetentionDays { get; init; } = 30;
}
