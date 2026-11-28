using FluentValidation;
using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Accounts;
using IndustryApp.Application.Accounts.Factories;
using IndustryApp.Application.Admin;
using IndustryApp.Application.Catalog;
using IndustryApp.Application.Common.Options;
using IndustryApp.Application.Contacts;
using IndustryApp.Application.Matching;
using IndustryApp.Application.Matching.Filters;
using IndustryApp.Application.Matching.Strategies;
using IndustryApp.Application.Notifications;
using IndustryApp.Application.Offers;
using IndustryApp.Application.Offers.Commands;
using IndustryApp.Application.Offers.Sorting;
using IndustryApp.Application.Reports;
using IndustryApp.Application.Reports.Expiration;
using IndustryApp.Application.Reports.Photos;
using IndustryApp.Application.Selection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace IndustryApp.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Application servisleri, validator'lar ve olay handler'ları. Servisler ve desen sınıfları
    /// (fabrikalar, stratejiler, filtreler) ilgili fazlarda buraya eklenir (T-13.6).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<IUnitOfWork>(includeInternalTypes: true);

        // UC-02: rapor oluşturma (Builder), fotoğraf yükleme ve süre dolumu; katalog önbelleği.
        services.AddMemoryCache();
        services.AddScoped<IPhotoService, PhotoService>();
        services.AddScoped<IReportExpirationService, ReportExpirationService>();

        // UC-04: seçim (Command + State), iletişim (Proxy), rapor detayı / tamamlama / iptal.
        services.AddScoped<IReportCommandFactory, ReportCommandFactory>();
        services.AddScoped<IOfferSelectionService, OfferSelectionService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<IReportService, ReportService>();

        // UC-04: teklif listesi ve sıralama stratejileri (PAT-04.4). Yeni sıralama = yeni sınıf + bir kayıt satırı.
        services.AddScoped<IOfferSortStrategy, PriceAscendingSort>();
        services.AddScoped<IOfferSortStrategy, FastestCompletionSort>();
        services.AddScoped<IOfferSortStrategy, NewestFirstSort>();
        services.AddScoped<IOfferService, OfferService>();

        // UC-03: ustanın iş listesi, iş detayı ve müsaitlik (endpoint 10, 21, 22).
        services.AddScoped<IMechanicJobService, MechanicJobService>();

        // UC-03: otomatik eşleştirme. Strateji (PAT-03.2) Matching:Strategy ile, filtre sırası (PAT-03.3) Matching:Filters
        // ile seçilir; yeni strateji veya filtre = yeni sınıf + bir kayıt satırı. Ayar açılışta doğrulanır.
        services.AddScoped<IMatchingStrategy, CityMatchingStrategy>();
        services.AddScoped<IMatchingStrategy, RadiusMatchingStrategy>();
        services.AddScoped<IMatchingStrategyResolver, MatchingStrategyResolver>();
        services.AddScoped<IMechanicFilter, ApprovedAndActiveFilter>();
        services.AddScoped<IMechanicFilter, SpecialtyFilter>();
        services.AddScoped<IMechanicFilter, AvailabilityFilter>();
        services.AddScoped<IMechanicFilter, DailyCapacityFilter>();
        services.AddScoped<IMechanicFilterChainBuilder, MechanicFilterChainBuilder>();
        services.AddScoped<IMatchingService, MatchingService>();
        services.AddSingleton<IValidateOptions<MatchingOptions>, MatchingOptionsValidator>();

        // YA-01: usta onayı ve hasar kategorisi yönetimi (endpoint 37–41).
        services.AddScoped<IMechanicApprovalService, MechanicApprovalService>();
        services.AddScoped<ICategoryAdminService, CategoryAdminService>();

        // UC-01: kayıt fabrikaları (PAT-01.1), kimlik, hesap ve kayıt formu katalogları.
        services.AddScoped<IUserProfileFactory, CustomerProfileFactory>();
        services.AddScoped<IUserProfileFactory, MechanicProfileFactory>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();

        // UC-01: rol paneli fabrika aileleri (PAT-01.2). Yeni rol = yeni fabrika + bir kayıt satırı.
        services.AddScoped<IDashboardFactory, CustomerDashboardFactory>();
        services.AddScoped<IDashboardFactory, MechanicDashboardFactory>();
        services.AddScoped<IDashboardFactory, AdminDashboardFactory>();
        services.AddScoped<ICatalogService, CatalogService>();

        // Bildirim hattı (T-9.3); handler'lar aşağıdaki taramayla gelir.
        services.AddScoped<INotificationService, NotificationService>();

        // Tüm IEventHandler<T> implementasyonları; yeni handler kayıt unutulmadan devreye girer.
        services.Scan(scan => scan
            .FromAssemblyOf<IUnitOfWork>()
            .AddClasses(classes => classes.AssignableTo(typeof(IEventHandler<>)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        return services;
    }
}
