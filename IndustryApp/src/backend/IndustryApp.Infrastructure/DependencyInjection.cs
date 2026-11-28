using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Common.Options;
using IndustryApp.Infrastructure.BackgroundJobs;
using IndustryApp.Infrastructure.Events;
using IndustryApp.Infrastructure.Imaging;
using IndustryApp.Infrastructure.Notifications;
using IndustryApp.Infrastructure.Identity;
using IndustryApp.Infrastructure.Persistence;
using IndustryApp.Infrastructure.Persistence.Repositories;
using IndustryApp.Infrastructure.Storage;
using IndustryApp.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IndustryApp.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Default";

    /// <summary>
    /// Kalıcılık, repository'ler, UnitOfWork, olay altyapısı ve kimlik (Identity, JWT, CurrentUser).
    /// UC-02 ile dosya deposu, görsel hattı ve arka plan işleri (süre dolumu, geçici dosya temizliği) eklendi.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"ConnectionStrings:{ConnectionStringName} tanımlı değil. Yerelde user-secrets, üretimde ortam değişkeni ile verilir.");

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICustomerProfileRepository, CustomerProfileRepository>();
        services.AddScoped<IMechanicProfileRepository, MechanicProfileRepository>();
        services.AddScoped<IDamageCategoryRepository, DamageCategoryRepository>();
        services.AddScoped<IVehicleTypeRepository, VehicleTypeRepository>();
        services.AddScoped<ILegalDocumentRepository, LegalDocumentRepository>();
        services.AddScoped<IAccidentReportRepository, AccidentReportRepository>();
        services.AddScoped<IReportMatchRepository, ReportMatchRepository>();
        services.AddScoped<IReportStatusHistoryRepository, ReportStatusHistoryRepository>();
        services.AddScoped<IOfferRepository, OfferRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IUserConsentRepository, UserConsentRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IDashboardReadRepository, DashboardReadRepository>();

        // Kimlik (UC-01, K-11): Identity çekirdeği yalnızca IdentityService içinden kullanılır.
        services.AddIdentityCore<ApplicationUser>(o =>
            {
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = true;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireLowercase = false;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.Lockout.AllowedForNewUsers = true;
                o.User.RequireUniqueEmail = true;
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // [ALL][PAT-X.2] Singleton (DI container)
        // Niyet   : Saat, olay kuyruğu, dosya deposu, görsel hattı ve dayanıklılık hattından uygulama boyunca tek örnek.
        // Neden   : Klasik statik Instance alanı test edilemez ve gizli bağımlılık yaratır; devre kesici ve olay kuyruğu
        //           her istekte yeniden oluşturulursa durumları (açık devre, bekleyen olaylar) kaybolur.
        // Kazanım : Tek örnek ömrünü DI belirler; testler aynı arayüzün sahte sürümünü verir.
        // Metrik  : Kodda statik Instance alanı 0; devre durumu çağrılar arasında korunur
        //           (ResilientChannel_OpensCircuitAfterFailures, TC-03.5.1).
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<InProcessEventDispatcher>();
        services.AddSingleton<IEventDispatcher>(sp => sp.GetRequiredService<InProcessEventDispatcher>());
        services.AddHostedService<EventProcessingBackgroundService>();

        // UC-02: dosya deposu (Adapter, PAT-02.4) ve görsel hattı (Decorator, PAT-02.3). Sıra dıştan içe okunur:
        // ExifStrip(Compression(Resize(Skia))) → önce çözülür, küçültülür, kalite belirlenir, meta veri silinir.
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IImageInfoReader, SkiaImageInfoReader>();
        services.AddSingleton<IImageProcessor>(sp =>
            new ExifStripProcessor(
                new CompressionProcessor(
                    new ResizeProcessor(new SkiaImageProcessor(), sp.GetRequiredService<IOptions<PhotosOptions>>()),
                    sp.GetRequiredService<IOptions<PhotosOptions>>())));
        // UC-03: bildirim kanalları (Adapter, PAT-03.5). E-posta kanalı Retry + Circuit Breaker + Timeout ile sarılır
        // (PAT-03.6). Pipeline ve sarmalayıcı singleton'dır: devre durumu kanal başına tek olmalıdır (PAT-X.2).
        services.AddSingleton<SmtpEmailChannel>();
        services.AddSingleton<INotificationChannel>(sp => new ResilientNotificationChannel(
            sp.GetRequiredService<SmtpEmailChannel>(),
            ResiliencePipelines.CreateEmail(sp.GetRequiredService<IOptions<ResilienceOptions>>().Value.Email),
            sp.GetRequiredService<ILogger<ResilientNotificationChannel>>()));
        services.AddSingleton<INotificationChannel, LoggingSmsChannel>();

        services.AddHostedService<ReportExpirationJob>();
        services.AddHostedService<TemporaryUploadCleanupJob>();
        services.AddHostedService<RefreshTokenCleanupJob>();

        return services;
    }
}
