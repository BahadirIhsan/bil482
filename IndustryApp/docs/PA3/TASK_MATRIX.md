# Görev Matrisi – PA3 (Kalan Use Case'ler ve v1.0)

BIL 482 Tasarım Desenleri · Ekip: **Ömer Efe Öztürk** (GitHub: `omerefeozturk`), **Bahadır İhsan Herdem** (GitHub: `BahadirIhsan`), **Doğukan Yıldırım** (PA3'te katıldı)

PA3'te kalan üç use case (UC-01'in kalanı, UC-02, UC-03) ve destekleyici akış YA-01 tamamlandı; sistem v1.0 olarak dört use case'i uçtan uca, yalnızca ekranlardan çalıştırır. Bu dosya kod, test ve doküman parçalarını kimin yazdığını ve kimin incelediğini listeler. Her üye kendi parçasını kendi GitHub hesabıyla gönderdi: Ömer'in UC-02 ve dağıtım işi PR #6, Doğukan'ın UC-03 teklif ve YA-01 işi PR #7, Bahadır'ın UC-03 eşleştirme/bildirim, UC-01 tamamlama ve güvenlik işi `users/feature_test/bahadir/ftest` dalından ayrı bir PR ile `main`'e girer.

İzlenebilirlik zinciri PA1 ve PA2'deki numaralarla aynıdır: `UC-0n → FR-0n.m → PAT-0n.m → kod yorumu // [UC-0n][PAT-0n.m] → test TC-0n.m.k → commit [UC-0n] <tür>: <açıklama>`.

## 1. Kod

### UC-02 Kaza raporu oluşturma · Ömer Efe Öztürk

| # | İş | Konum | Desen / izlenebilirlik | Yazan | İnceleyen |
|---|----|-------|------------------------|-------|-----------|
| K1 | Dosya deposu `LocalFileStorage` (yol geçişi koruması) | `Infrastructure/Storage/` | PAT-02.4 Adapter · FR-02.1 | Ömer Efe Öztürk | Bahadır İhsan Herdem |
| K2 | Görsel hattı: `SkiaImageProcessor`, `ResizeProcessor`, `CompressionProcessor`, `ExifStripProcessor` (SkiaSharp) | `Infrastructure/Imaging/` | PAT-02.3 Decorator · FR-02.1 | Ömer Efe Öztürk | Bahadır İhsan Herdem |
| K3 | `PhotoService`, `PhotosController` (endpoint 14, 15) | `Application/Reports/Photos/`, `WebApi/Controllers/` | FR-02.1, alt. akış 2a | Ömer Efe Öztürk | Bahadır İhsan Herdem |
| K4 | `ReportService.CreateAsync` (Builder), `ListMineAsync` (endpoint 16, 17), katalog ağacı ve araç türleri önbelleği (endpoint 11, 12) | `Application/Reports/`, `Application/Catalog/` | PAT-02.1 Builder, PAT-02.2 Composite · FR-02.2, FR-02.3 | Ömer Efe Öztürk | Doğukan Yıldırım |
| K5 | `ReportExpirationJob`, `TemporaryUploadCleanupJob`, `ReportExpiredNotificationHandler` | `Infrastructure/BackgroundJobs/`, `Application/Notifications/Handlers/` | PAT-04.1 State · FR-02.4 | Ömer Efe Öztürk | Bahadır İhsan Herdem |
| K6 | Rapor sihirbazı (5 adım), `MyReportsView`, `PhotoGallery`, katalog hook'ları | `modules/reports/`, `modules/catalog/` | FR-02.1 – FR-02.3 | Ömer Efe Öztürk | Doğukan Yıldırım |
| K7 | Docker imajları, Compose, Caddy, gece yedeği ve yedek doğrulama | `src/backend/Dockerfile`, `src/frontend/industryapp-web/Dockerfile`, `docker-compose.yml`, `deploy/` | SDD 15 | Ömer Efe Öztürk | Bahadır İhsan Herdem |

### UC-03 Eşleştirme ve bildirim, UC-01 tamamlama, güvenlik · Bahadır İhsan Herdem

| # | İş | Konum | Desen / izlenebilirlik | Yazan | İnceleyen |
|---|----|-------|------------------------|-------|-----------|
| K8 | Eşleştirme stratejileri `CityMatchingStrategy`, `RadiusMatchingStrategy`, `MatchingStrategyResolver`, açılış doğrulaması `MatchingOptionsValidator` | `Application/Matching/Strategies/`, `Application/Matching/` | PAT-03.2 Strategy · FR-03.1, K-03 | Bahadır İhsan Herdem | Doğukan Yıldırım |
| K9 | Filtre zinciri `MechanicFilterBase` (Template Method), `ApprovedAndActiveFilter`, `SpecialtyFilter`, `AvailabilityFilter`, `DailyCapacityFilter`, `MechanicFilterChainBuilder` | `Application/Matching/Filters/` | PAT-03.3 Chain of Responsibility · FR-03.1 | Bahadır İhsan Herdem | Doğukan Yıldırım |
| K10 | `MatchingService` (en fazla 20 usta, idempotent, iz logu), `AccidentReportCreatedMatchingHandler`, `MechanicsMatchedNotificationHandler` (NEW_JOB / NO_MECHANIC_FOUND) | `Application/Matching/`, `Application/Notifications/Handlers/` | PAT-03.1 Publish–Subscribe · FR-03.1, FR-03.2, alt. akış 2a | Bahadır İhsan Herdem | Doğukan Yıldırım |
| K11 | Bildirim kanalları `SmtpEmailChannel` (MailKit, HTML şablonları), `LoggingSmsChannel` (maskeli log), `ResilientNotificationChannel` + Polly hattı (`ResiliencePipelines`), teslim kayıtları; `NotificationService` alıcı adresini kimlikten okur | `Infrastructure/Notifications/`, `Application/Notifications/` | PAT-03.5 Adapter, PAT-03.6 Circuit Breaker · FR-03.2, FR-03.5, NFR-R3 | Bahadır İhsan Herdem | Ömer Efe Öztürk |
| K12 | Rol paneli fabrikaları `IDashboardFactory`, `CustomerDashboardFactory`, `MechanicDashboardFactory`, `AdminDashboardFactory`; `DashboardReadRepository`; `AccountService` panel ve profil; `AccountController` (endpoint 6–9) | `Application/Accounts/Factories/`, `Application/Accounts/`, `Infrastructure/Persistence/Repositories/`, `WebApi/Controllers/` | PAT-01.2 Abstract Factory · FR-01.4, FR-01.1 | Bahadır İhsan Herdem | Ömer Efe Öztürk |
| K13 | Frontend: `useDashboard`, `menuRegistry.ts`, rol layout'larının menüsü backend'den, `CustomerDashboardView`, `MechanicDashboardView`, `AdminDashboardView`, `ProfileView` (`CustomerProfileForm`, `MechanicProfileForm`, sözleşme geçmişi), onay ekranında ret gerekçesi | `modules/account/`, `modules/admin/views/AdminDashboardView.tsx`, `app/layouts/` | PAT-01.2 · FR-01.4, YA-01 a | Bahadır İhsan Herdem | Doğukan Yıldırım |
| K14 | Güvenlik: fotoğraf yükleme sınırı (`upload` politikası, `PhotosController`'da `[EnableRateLimiting]`), forwarded headers, CORS, `nosniff` / `no-referrer` başlıkları, `PhoneMaskingEnricher`, `RefreshTokenCleanupJob` | `WebApi/Extensions/`, `Infrastructure/Logging/`, `Infrastructure/BackgroundJobs/` | NFR-S6, SDD 12.2, 13.2, 15.2 | Bahadır İhsan Herdem | Ömer Efe Öztürk |
| K15 | Yerel test SMTP sunucusu (Mailpit, `--profile dev`), `Email:AppBaseUrl`, `Maintenance` ve `ForwardedHeaders` ayarları; `database/dev/uc04-dev-data.sql` silindi | `docker-compose.yml`, `appsettings*.json`, `database/dev/` | SDD 15.1, A-1 | Bahadır İhsan Herdem | Ömer Efe Öztürk |

### UC-03 Teklif verme ve YA-01 · Doğukan Yıldırım

| # | İş | Konum | Desen / izlenebilirlik | Yazan | İnceleyen |
|---|----|-------|------------------------|-------|-----------|
| K16 | `OfferService` teklif verme, güncelleme, geri çekme, listeleme (fiyat Decorator zinciri `PriceChain`); `OffersController` (endpoint 23–26, 28) | `Application/Offers/`, `WebApi/Controllers/` | PAT-03.4 Decorator · FR-03.3, alt. akış 6a, 7a, 7b | Doğukan Yıldırım | Bahadır İhsan Herdem |
| K17 | Usta iş listesi ve detayı, müsaitlik (endpoint 10, 21, 22), `MechanicJobsController`; teklif bildirim ve anlık güncelleme handler'ları | `Application/Reports/`, `WebApi/Controllers/MechanicJobsController.cs`, `Application/Notifications/Handlers/` | FR-03.4, K-06, PAT-03.1 | Doğukan Yıldırım | Bahadır İhsan Herdem |
| K18 | `JobsView` (NEW_JOB pop-up), `JobDetailView` (`PhotoGallery` yeniden kullanıldı), `OfferForm`, `MyOffersView`, `AvailabilityToggle` | `modules/mechanicJobs/`, `modules/offers/` | FR-03.3, FR-03.4 | Doğukan Yıldırım | Ömer Efe Öztürk |
| K19 | YA-01: `MechanicApprovalService`, `CategoryAdminService` (önbellek temizleme), `AdminMechanicsController`, `AdminCategoriesController` (endpoint 37–41; 40'taki `GET` pasifleri de içeren ağacı döner), admin ekranları | `Application/Admin/`, `WebApi/Controllers/Admin*`, `modules/admin/` | PAT-03.1, PAT-02.2 · FR-01.3, FR-02.2 | Doğukan Yıldırım | Ömer Efe Öztürk |

Ortak: her üye kendi desen sınıflarına yorum şablonunu (Niyet, Neden, Kazanım, Metrik) ekledi; desen sınıfları `// [UC-0n][PAT-0n.m]` ile işaretlidir.

## 2. Testler

Ayrıntılı sonuçlar `docs/PA3/TestReport.xlsx` içindedir. 29/11/2026 itibarıyla `dotnet test`: 172 birim, 13 entegrasyon testi, hepsi geçiyor. Satır kapsamı: Domain %89,4, Application %78,1 (hedef %70), desen sınıfları %91,4 (hedef %90).

| Kod | Test | Konum | Yazan |
|-----|------|-------|-------|
| TC-01.1.1, TC-01.2.1 | Kayıt fabrikası (`Register_EachRole_UsesItsOwnProfileFactory`) ve zorunlu sözleşme | `UnitTests/Application/Accounts/AuthServiceTests.cs` | Bahadır İhsan Herdem |
| TC-01.3.1 | `PendingMechanic_CannotSubmitOffer` | `IntegrationTests/Uc01/MechanicApprovalIntegrationTests.cs` | Doğukan Yıldırım |
| TC-01.3.2 | `Approve_PendingMechanic_RaisesMechanicApprovedEvent` | `UnitTests/Application/Admin/MechanicApprovalServiceTests.cs` | Doğukan Yıldırım |
| TC-01.4.1 | `DashboardFactory_EachRole_ReturnsOwnFamily` | `UnitTests/Application/Accounts/DashboardFactoryTests.cs` | Bahadır İhsan Herdem |
| TC-02.1.1 – TC-02.1.3, TC-02.2.1, TC-02.3.2, TC-02.3.3, TC-02.4.1 | Görsel hattı, depo, fotoğraf, Composite, rapor oluşturma, süre dolumu | `UnitTests/Infrastructure/`, `UnitTests/Application/{Photos,Reports}/`, `UnitTests/Domain/`, `IntegrationTests/Uc02/` | Ömer Efe Öztürk |
| TC-02.2.2 | `CreateCategory_FourthLevel_ReturnsMaxDepth` | `UnitTests/Application/Admin/CategoryAdminServiceTests.cs` | Doğukan Yıldırım |
| TC-02.3.1, TC-03.3.1 | Builder ve fiyat Decorator (v0.1) | `UnitTests/Domain/` | Bahadır İhsan Herdem |
| TC-03.1.1 | `FilterChain_ExcludesUnapprovedAndBusy` | `UnitTests/Application/Matching/MechanicFilterChainTests.cs` | Bahadır İhsan Herdem |
| TC-03.1.2 | `StrategyResolver_UsesConfiguredStrategy` | `UnitTests/Application/Matching/MatchingStrategyTests.cs` | Bahadır İhsan Herdem |
| TC-03.1.3 | `MatchAsync_NoCandidate_PublishesEmptyMatchedEvent` | `UnitTests/Application/Matching/MatchingServiceTests.cs` | Bahadır İhsan Herdem |
| TC-03.2.1 | `NotifyAsync_InAppAndEmail_RecordsEachDelivery` | `UnitTests/Application/Notifications/NotificationServiceTests.cs` | Bahadır İhsan Herdem |
| TC-03.3.2 – TC-03.3.4 | Teklif: eşleşmeyen usta, ikinci teklif, geri çekme | `UnitTests/Application/Offers/OfferSubmissionServiceTests.cs` | Doğukan Yıldırım |
| TC-03.4.1 | `MechanicJobDetail_NeverContainsOtherOffers` | `IntegrationTests/Uc03/MechanicJobIntegrationTests.cs` | Doğukan Yıldırım |
| TC-03.5.1 | `ResilientChannel_OpensCircuitAfterFailures` | `UnitTests/Infrastructure/ResilientNotificationChannelTests.cs` | Bahadır İhsan Herdem |
| TC-04.1.1 – TC-04.4.2 | PA2 testleri (State, Command, Proxy, sıralama, eşzamanlılık) | PA2'deki konumlar | PA2'deki gibi |
| – | Eşleştirme gerçek PostgreSQL üzerinde (CITY sorgusu + zincir + `report_matches` + olay + usta paneli), NEW_JOB handler'ı, profil düzenleme, log maskeleme, sahte SMTP sunucusuyla e-posta kanalı, durum makinesinin tüm geçiş tablosu | `IntegrationTests/Uc03/MatchingIntegrationTests.cs`, `UnitTests/Application/{Matching,Accounts}/`, `UnitTests/Infrastructure/{PhoneMaskingEnricher,SmtpEmailChannel}Tests.cs`, `UnitTests/Domain/ReportStateTransitionTests.cs` | Bahadır İhsan Herdem |
| – | Teklif, iş, admin servis testleri | `UnitTests/Application/{Offers,Reports,Admin}/` | Doğukan Yıldırım |
| – | Katalog, fotoğraf, rapor, süre dolumu, temizlik işi testleri; Testcontainers fikstürü | `UnitTests/`, `IntegrationTests/Infrastructure/` | Ömer Efe Öztürk |

Uçtan uca senaryolar (SDD 14.3) planda E2E-02, 04, 05, 08 Ömer Efe Öztürk'e; E2E-01, 03, 10 Doğukan Yıldırım'a; E2E-06, 07, 09 Bahadır İhsan Herdem'e atanmıştı. 29/11/2026'da on senaryonun tamamı ve Docker gerektiren entegrasyon testleri Bahadır İhsan Herdem tarafından üretim yığını yerelde (Caddy HTTPS + API + PostgreSQL) kurularak koşuldu; test raporunda "Yürüten" koşan kişiyi, Notlar testi yazanı gösterir. Test raporunun şablonunu ve özet sayfasını Doğukan Yıldırım hazırladı. Gerçek sunucuya alındıktan sonra senaryolar demo öncesi iki tarayıcı ve bir telefonla tekrar koşulur.

## 3. Dokümanlar

Software Design Document (`docs/PA3/SoftwareDesignDocument.pdf`). Dokümanın kendi görev matrisi ilk sayfalarındadır; özeti aşağıdadır.

| # | İş | Sorumlu | İnceleyen |
|---|----|---------|-----------|
| T1 | Bölüm 1–4: genel bakış, bağlam, özellikler, varsayımlar | Ömer Efe Öztürk | Doğukan Yıldırım |
| T2 | Bölüm 5–6: mimari, bileşenler, arayüzler, diyagramlar | Bahadır İhsan Herdem | Ömer Efe Öztürk |
| T3 | Bölüm 7: ER diyagramı, veri depolama, veri akışı, doğrulama kuralları | Doğukan Yıldırım | Bahadır İhsan Herdem |
| T4 | Bölüm 8: UC-02 ve UC-04 desenleri, sınıf ve sıra diyagramları | Ömer Efe Öztürk | Bahadır İhsan Herdem |
| T5 | Bölüm 8: UC-01 desenleri, UC-03 eşleştirme ve bildirim desenleri | Bahadır İhsan Herdem | Doğukan Yıldırım |
| T6 | Bölüm 8: fiyat Decorator (PAT-03.4); Bölüm 10: arayüz taslakları | Doğukan Yıldırım | Ömer Efe Öztürk |
| T7 | Bölüm 9 ve 11: uygulama notları, dış arayüzler | Ömer Efe Öztürk | Doğukan Yıldırım |
| T8 | Bölüm 12–13: performans, hata yönetimi ve loglama | Bahadır İhsan Herdem | Ömer Efe Öztürk |
| T9 | Bölüm 14: test edilebilirlik, test planı, test raporu bağlantısı | Doğukan Yıldırım | Bahadır İhsan Herdem |
| T10 | Bölüm 15: dağıtım ve kurulum | Ömer Efe Öztürk | Bahadır İhsan Herdem |
| T11 | Bölüm 16–17, son kontrol, PDF çıktısı, GitHub'a yükleme | Ömer Efe Öztürk | Doğukan Yıldırım |

Repo dosyaları:

| İş | Sorumlu |
|----|---------|
| `docs/PA3/TestReport.xlsx` (şablon, özet sayfası) | Doğukan Yıldırım |
| `docs/PA3/TestReport.xlsx` (otomatik testlerin ve E2E senaryolarının koşumu, sonuçlar), SDD Ek A | Bahadır İhsan Herdem |
| `IndustryApp/README.md` (v1.0 kurulum, Mailpit, ekrandan uçtan uca deneme), `docs/PA3/TASK_MATRIX.md`, kök `README.md` | Bahadır İhsan Herdem |
| `deploy/` betikleri ve üretim kurulum adımları | Ömer Efe Öztürk |
| Son kontrol (02/12/2026): kod–SDD karşılaştırması, testlerin yeniden koşumu, SDD 8.1 yazım hatası (Kazanım), SDD Ek A güncellemesi (A.1'e üç satır, A.3), TC-01.2.1 kod etiketi | Ömer Efe Öztürk |

## 4. Önceki fazlardan gelen parçalar

| Sürüm | İş | Yazan |
|-------|----|-------|
| v0.1 (PA1) | 6 projeli çözüm, domain modeli ve desen iskeletleri, 21 tablolu şema, olay veriyolu, `UnitOfWork` | Ömer Efe Öztürk |
| v0.1 (PA1) | PA1 dokümanları, domain birim testleri, frontend iskeleti | Bahadır İhsan Herdem |
| v0.2 (PA2) | UC-04: Command, seçim, iletişim ve rapor servisleri, ekranlar | Ömer Efe Öztürk |
| v0.2 (PA2) | UC-01 kayıt (Factory Method), kimlik, JWT, sıralama stratejileri, bildirimler ve SignalR, frontend ortak katmanı | Bahadır İhsan Herdem |

Ayrıntı: `docs/PA2/TASK_MATRIX.md`.
