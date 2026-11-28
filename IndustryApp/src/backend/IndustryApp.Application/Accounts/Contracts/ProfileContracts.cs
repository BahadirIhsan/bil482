namespace IndustryApp.Application.Accounts.Contracts;

/// <summary>Müşteri profil alanları (me yanıtında).</summary>
public sealed record CustomerProfileResponse(string City, string? District);

/// <summary>Usta profil alanları (me yanıtında). Vergi numarası salt okunurdur; ret gerekçesi durum ekranında gösterilir.</summary>
public sealed record MechanicProfileResponse(
    string WorkshopName,
    string TaxNumber,
    string City,
    string District,
    string Address,
    double Latitude,
    double Longitude,
    IReadOnlyCollection<int> SpecialtyCategoryIds,
    short DailyCapacity,
    bool IsAvailable,
    string ApprovalStatus,
    string? RejectionReason);

/// <summary>Kullanıcının onayladığı sözleşme sürümü (FR-01.2): hangi sürüm, hangi tarih.</summary>
public sealed record ConsentResponse(string Code, string Title, string Version, DateTimeOffset AcceptedAt);

/// <summary>Ad ve telefon her iki rolde ortaktır; users tablosunda tek kaynaktan tutulur (MatchView yeni numarayı görür).</summary>
public interface IUpdateUserProfileRequest
{
    string FullName { get; }

    string Phone { get; }
}

/// <summary>PUT /api/account/customer-profile (endpoint 8).</summary>
public interface IUpdateCustomerProfileRequest : IUpdateUserProfileRequest
{
    string City { get; }

    string? District { get; }
}

/// <summary>PUT /api/account/mechanic-profile (endpoint 9). Vergi numarası değiştirilemez.</summary>
public interface IUpdateMechanicProfileRequest : IUpdateUserProfileRequest
{
    string WorkshopName { get; }

    string City { get; }

    string District { get; }

    string Address { get; }

    double Latitude { get; }

    double Longitude { get; }

    IReadOnlyCollection<int> SpecialtyCategoryIds { get; }

    short DailyCapacity { get; }
}
