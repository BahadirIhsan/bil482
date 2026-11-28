using IndustryApp.Application.Common;
using IndustryApp.Application.Offers.Contracts;
using IndustryApp.Domain.Reports;

namespace IndustryApp.Application.Reports.Contracts;

/// <summary>Ustanın iş listesi sorgusu (endpoint 21).</summary>
public interface IMechanicJobsQuery : IPagedQuery
{
    MechanicJobFilter Filter { get; }
}

/// <summary>Müsaitlik isteği (endpoint 10). Müsait olmayan usta yeni eşleştirmelere girmez (AvailabilityFilter).</summary>
public interface ISetAvailabilityRequest
{
    bool IsAvailable { get; }
}

/// <summary>
/// Ustanın gördüğü rapor detayı (endpoint 22). Kapalı teklif kuralı (K-06) modelin şekliyle garanti edilir: teklif
/// listesi alanı hiç yoktur, yalnızca ustanın kendi teklifi (MyOffer) vardır. Konum ilçe düzeyindedir; müşterinin adı,
/// telefonu ve açık adresi bu modelde yoktur, seçim sonrası yalnızca eşleşme ekranında (endpoint 32) görünür.
/// </summary>
public sealed record MechanicJobDetailResponse(
    Guid ReportId,
    ReportStatus Status,
    string City,
    string? District,
    string? Description,
    string VehicleTypeName,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool CanSubmitOffer,
    IReadOnlyList<ReportDamageItemResponse> DamageItems,
    IReadOnlyList<Guid> PhotoIds,
    OfferResponse? MyOffer);
