using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Application.Accounts.Factories;
using IndustryApp.Application.Common;
using IndustryApp.Domain.Accounts;
using IndustryApp.Domain.Reports;

namespace IndustryApp.Application.Accounts;

public sealed class AccountService(
    IIdentityService identity,
    ICurrentUser currentUser,
    IEnumerable<IDashboardFactory> dashboardFactories,
    ICustomerProfileRepository customers,
    IMechanicProfileRepository mechanics,
    IDamageCategoryRepository categories,
    IUserConsentRepository consents,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock) : IAccountService
{
    // Birden çok rolü olan kullanıcıda panel en yetkili rolden kurulur (frontend primaryRole ile aynı sıra).
    private static readonly string[] RolePriority = [RoleNames.Admin, RoleNames.Mechanic, RoleNames.Customer];

    public async Task<Result<MeResponse>> GetMeAsync(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var claims = await identity.GetClaimsAsync(userId, ct);
        var contact = claims is null ? null : await identity.GetContactAsync(userId, ct);
        if (claims is null || contact is null)
            return Errors.Auth.TokenExpired; // hesap pasifleştirilmiş veya silinmiş

        CustomerProfileResponse? customer = null;
        if (claims.Roles.Contains(RoleNames.Customer) && await customers.GetAsync(userId, ct) is { } c)
            customer = new CustomerProfileResponse(c.City, c.District);

        MechanicProfileResponse? mechanic = null;
        if (claims.Roles.Contains(RoleNames.Mechanic) && await mechanics.GetAsync(userId, ct) is { } m)
            mechanic = new MechanicProfileResponse(
                m.WorkshopName, m.TaxNumber, m.City, m.District, m.Address, m.Latitude, m.Longitude,
                m.Specialties.Select(s => s.DamageCategoryId).OrderBy(id => id).ToList(),
                m.DailyCapacity, m.IsAvailable, m.ApprovalStatus.ToString(), m.RejectionReason);

        return new MeResponse(
            claims.UserId, claims.FullName, claims.Email, contact.Phone, claims.Roles, claims.MechanicStatus,
            customer, mechanic, await consents.ListByUserAsync(userId, ct));
    }

    /// <summary>[UC-01][PAT-01.2] Rolün fabrikası bir kez seçilir; menü, özet ve hızlı işlemler aynı aileden üretilir.</summary>
    public async Task<Result<DashboardResponse>> GetDashboardAsync(CancellationToken ct)
    {
        var factory = RolePriority
            .Where(currentUser.IsInRole)
            .Select(role => dashboardFactories.FirstOrDefault(f => f.Role == role))
            .FirstOrDefault(f => f is not null);
        if (factory is null)
            return Errors.Auth.UnknownRole;

        return new DashboardResponse(
            factory.Role,
            factory.CreateMenu(),
            await factory.CreateSummaryAsync(currentUser.UserId, ct),
            factory.CreateQuickActions());
    }

    public async Task<Result> UpdateCustomerProfileAsync(IUpdateCustomerProfileRequest request, CancellationToken ct)
    {
        var profile = await customers.GetAsync(currentUser.UserId, ct);
        if (profile is null)
            return Errors.Accounts.ProfileNotFound;

        // Domain kuralı önce çalışır; ad/telefon ve profil aynı DbContext üzerinden birlikte kaydedilir.
        profile.Update(request.City, request.District, clock.UtcNow);
        var updated = await identity.UpdateProfileAsync(currentUser.UserId, request.FullName, request.Phone, ct);
        if (updated.IsFailure)
            return updated;

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> UpdateMechanicProfileAsync(IUpdateMechanicProfileRequest request, CancellationToken ct)
    {
        var profile = await mechanics.GetAsync(currentUser.UserId, ct);
        if (profile is null)
            return Errors.Accounts.ProfileNotFound;

        // Kayıttaki kural (MechanicProfileFactory): uzmanlıklar aktif 1. seviye kategoriler olmalı.
        var specialtyIds = request.SpecialtyCategoryIds.Distinct().ToList();
        var found = await categories.GetByIdsAsync(specialtyIds, ct);
        if (found.Count != specialtyIds.Count || found.Any(c => !c.IsRoot || !c.IsActive))
            return Errors.Auth.InvalidSpecialty;

        profile.UpdateDetails(
            request.WorkshopName, request.City, request.District, request.Address,
            new GeoLocation(request.Latitude, request.Longitude), specialtyIds, request.DailyCapacity, clock.UtcNow);
        var updated = await identity.UpdateProfileAsync(currentUser.UserId, request.FullName, request.Phone, ct);
        if (updated.IsFailure)
            return updated;

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
