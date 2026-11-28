# IndustryApp

## Proje

IndustryApp, kaza geçirmiş araç sahiplerini sanayi ustalarıyla buluşturan bir ters açık artırma pazaryeridir. Müşteri hasarı fotoğraf ve adım adım kriterlerle raporlar. Sistem uygun ustaları olay tabanlı olarak bulup bilgilendirir. Ustalar kapalı teklif verir, müşteri birini seçer. İletişim bilgileri yalnızca eşleşme anında açılır ve seçim belirli bir süre içinde geri alınabilir.

- Ders: BIL 482 Tasarım Desenleri · Ekip: Ömer Efe Öztürk, Bahadır İhsan Herdem, Doğukan Yıldırım
- Mimari: Clean Architecture ile katmanlı modüler monolit (.NET 8 Web API + React/TypeScript). Modüller arasında in-process publish–subscribe olay veriyolu kullanılır.
- Use case'ler: UC-01 rol bazlı kayıt ve giriş, UC-02 kaza raporu, UC-03 iş bildirimi ve teklif, UC-04 teklif seçimi ve iletişim; destekleyici akış YA-01 usta onayı ve katalog
- Dokümanlar: `docs/PA1` (Project Definition, Project Plan, SRS, Architecture Overview, Pattern–Use Case Mapping), `docs/PA2` (UC-04 SDD), `docs/PA3` (güncel SDD, test raporu, görev matrisi)

Durum: **Faz 4 – v1.0, tüm use case'ler** (PA3). Dört use case ve YA-01 uçtan uca, yalnızca ekranlardan çalışır; seed veya yerel test verisi betiği yoktur.

| Use case | Ne çalışır | Desenler |
|----------|------------|----------|
| UC-01 | Rol bazlı kayıt ve giriş, rol paneli (menü + özet + hızlı işlem backend'den), profil düzenleme, sözleşme onay geçmişi | PAT-01.1 Factory Method, PAT-01.2 Abstract Factory |
| UC-02 | 5 adımlı rapor sihirbazı, 1–8 fotoğraf (küçültme, sıkıştırma, EXIF/GPS silme), Raporlarım, 72 saatlik süre dolumu | PAT-02.1 Builder, PAT-02.2 Composite, PAT-02.3 Decorator, PAT-02.4 Adapter |
| UC-03 | Rapor kaydedilince arka planda otomatik eşleştirme (şehir/yarıçap stratejisi + 4 filtreli zincir), NEW_JOB pop-up'ı ve e-postası, kapalı teklif verme/güncelleme/geri çekme | PAT-03.1 Publish–Subscribe, PAT-03.2 Strategy, PAT-03.3 Chain of Responsibility, PAT-03.4 Decorator, PAT-03.5 Adapter, PAT-03.6 Circuit Breaker |
| UC-04 | Teklifleri sıralama, seçim ve 10 dakika içinde geri alma, iletişim bilgisinin yalnızca eşleşen taraflara açılması | PAT-04.1 State, PAT-04.2 Command, PAT-04.3 Proxy, PAT-04.4 Strategy |
| YA-01 | Usta onayı / gerekçeli ret, hasar kategorisi ekleme / yeniden adlandırma / pasifleştirme | PAT-03.1, PAT-02.2 |

Tasarım: `docs/PA3/SoftwareDesignDocument.pdf` · Test raporu: `docs/PA3/TestReport.xlsx` · İş bölümü: `docs/PA3/TASK_MATRIX.md`.

## Gereksinimler

- .NET 8 SDK (sürüm `src/backend/global.json` ile 8.0.4xx'e sabitlenmiştir)
- Node 20 veya üzeri (frontend)
- Docker ve Docker Compose (yerel PostgreSQL 16)

## Yerel çalıştırma

Komutlar repo kökünden çalıştırılır.

**1. Veritabanı ve test SMTP sunucusu.** Yerelde `db` ve isteğe bağlı olarak `mailpit` konteyneri çalışır. Mailpit, uygulamanın gönderdiği e-postaları (yeni iş, usta onayı) http://localhost:8025 adresinde gösterir; açık değilse e-posta teslimleri `Failed` / `CircuitOpen` olarak kaydedilir, uygulama içi bildirimler etkilenmez.

```bash
docker compose --profile dev up -d db mailpit
```

Makinenizde 5432 portu doluysa (ör. Homebrew PostgreSQL), repo köküne bir `.env` dosyası koyup başka port verin. `.env` repoya girmez.

```bash
echo "DB_PORT=5433" > .env
docker compose up -d db
```

**2. Gizli ayarlar.** Bağlantı dizesi ve JWT anahtarı user-secrets'ta tutulur, repoya girmez. Portu 1. adımdaki değere göre yazın.

```bash
cd src/backend/IndustryApp.WebApi
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=industryapp;Username=industryapp;Password=localdev"
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 64 | tr -d '\n')"
cd ../../..
```

**3. Şema ve referans veri.** `dotnet-ef` aracı repoda yerel araç olarak tanımlıdır (`src/backend/.config/dotnet-tools.json`).

```bash
cd src/backend
dotnet tool restore
dotnet ef database update -p IndustryApp.Infrastructure -s IndustryApp.WebApi
cd ../..
docker compose exec -T db psql -U industryapp -d industryapp < database/reference-data.sql
```

Kontrol: `SELECT level, count(*) FROM damage_categories GROUP BY level;` üç seviyeyi döndürmeli, `roles` tablosunda 3 satır olmalı. Veritabanında seed yoktur. Kullanıcı, rapor ve teklif gibi işlem verileri yalnızca uygulama ekranlarından oluşur. İlk admin için `database/admin-bootstrap.sql` kullanılır.

**4. API.**

```bash
cd src/backend
dotnet build        # uyarılar hata sayılır (TreatWarningsAsErrors)
dotnet test         # birim + entegrasyon (entegrasyon testleri için Docker açık olmalı; PostgreSQL 16 Testcontainer)
dotnet test --collect:"XPlat Code Coverage"   # kapsam raporu (NFR-M3)
dotnet run --project IndustryApp.WebApi
```

Açılışta ayarlar doğrulanır: bilinmeyen `Matching:Strategy` kodu veya `Matching:Filters` adı uygulamayı başlatmaz.

- Swagger: http://localhost:5080/swagger
- Sağlık kontrolü (veritabanı bağlantısı dahil): http://localhost:5080/health
- Loglar: konsol ve `IndustryApp.WebApi/logs/api-YYYYMMDD.log`. Her yanıt `X-Correlation-Id` başlığı taşır.

**5. Frontend.** `src/frontend/industryapp-web` altında yer alır. Vite geliştirme sunucusu `/api` ve `/hubs` isteklerini `http://localhost:5080`'e yönlendirir.

```bash
cd src/frontend/industryapp-web
npm install
npm run dev         # http://localhost:5173
```

**6. Uçtan uca deneme (yalnızca ekranlardan).** API, frontend ve Mailpit açıkken, iki tarayıcı penceresiyle (biri gizli pencere):

1. http://localhost:5173/register üzerinden bir yönetici adayı müşteri (`admin@test.local`), bir müşteri ve iki usta kaydedin. Ustalar aynı ilde olmalı ve uzmanlıklarından biri raporda seçilecek hasar bölgesinin ana kategorisi olmalıdır. Geliştirme ortamında kayıt/giriş sınırı dakikada 30'dur (`appsettings.Development.json`); üretimde 3/5.
2. Yönetici adayını admin yapın (`database/admin-bootstrap.sql` içindeki e-postayı düzenleyip çalıştırın), çıkış yapıp tekrar girin:

```bash
docker compose exec -T db psql -U industryapp -d industryapp < database/admin-bootstrap.sql
```

3. **YA-01:** Yönetim panelinde "Usta onayları" → ustaları onaylayın. Onay bildirimi gelince usta ekranı kendiliğinden iş ekranına geçer; Mailpit'te "Hesabınız onaylandı" e-postası görünür.
4. **UC-02 → UC-03:** Müşteri "Hasar bildir" ile sihirbazı açar, fotoğraf yükler, hasar bölgesini, aracı ve konumu seçer, raporu gönderir. Birkaç saniye içinde eşleşen ustalarda "Yeni iş" pop-up'ı çıkar ve Mailpit'e e-posta düşer. API logunda eşleştirme özeti yazar: `Rapor … eşleştirildi (CITY): 3 aday → 2 usta; elenen: 1'i Availability`.
5. **UC-03:** Ustalar iş detayında fiyat kalemlerini girip teklif verir; birbirlerinin tekliflerini görmezler. Müşterinin rapor ekranı sayfa yenilenmeden güncellenir.
6. **UC-04:** Müşteri teklifleri sıralar, birini seçer, isterse 10 dakika içinde "Vazgeç" der; "Eşleşmeye git" iletişim bilgisini gösterir, seçilmeyen usta maskeli numara görür.
7. **UC-01:** Profil sayfasında telefon, adres, uzmanlık ve günlük kapasite değiştirilir; usta panelindeki müsaitlik anahtarı kapatılınca usta yeni eşleştirmelere girmez.

Circuit Breaker gösterimi (E2E-06): `docker compose stop mailpit` sonrası birkaç rapor açın; uygulama içi bildirimler sürer, `notification_deliveries` tablosunda önce `Failed`, sonra `CircuitOpen` satırları oluşur ve yönetim panelindeki "Başarısız bildirim" kartı artar.

**Migration ekleme.** Şema değişikliği önce teknik tasarım dokümanında güncellenir, sonra koda geçer.

```bash
cd src/backend
dotnet ef migrations add <Ad> -p IndustryApp.Infrastructure -s IndustryApp.WebApi -o Persistence/Migrations
dotnet ef migrations script -p IndustryApp.Infrastructure -s IndustryApp.WebApi -o ../../database/initial.sql
```

Üretimde uygulama açılırken migration yapılmaz. Dağıtım adımında migrations bundle çalıştırılır (Faz 4).

## Üretime dağıtım

Tek Linux sunucu (Ubuntu LTS, 2 vCPU / 4 GB), üç konteyner: `web` (Caddy 2 + derlenmiş SPA, otomatik HTTPS), `api` (.NET 8, migration bundle `efbundle` imajın içinde), `db` (PostgreSQL 16, dışarı açılmaz). Ayrıntı ve gerekçeler: SDD bölüm 15. Aşağıdaki adımlar 29/11/2026'da `DOMAIN=localhost` ile yerelde baştan sona denendi; sağlık kontrolü, HTTPS, HSTS ve E2E-01 – E2E-10 bu yığında geçti.

1. Sunucuya Docker ve Compose eklentisini kurun; `ufw` ile yalnızca 22, 80 ve 443'ü açın. Alan adının A kaydını sunucu IP'sine yönlendirin.
2. Repoyu klonlayın, `deploy/.env.example` dosyasını `IndustryApp/.env` olarak kopyalayıp doldurun (`DOMAIN`, `DB_PASSWORD`, `JWT_SIGNING_KEY` için `openssl rand -base64 64 | tr -d '\n'`, `SMTP_HOST`, `SMTP_USER`, `SMTP_PASSWORD`). `.env` repoya girmez.
3. Veritabanı, şema ve referans veri:

```bash
cd IndustryApp
docker compose up -d db
docker compose build api web
docker compose run --rm --entrypoint ./efbundle api --connection "Host=db;Database=industryapp;Username=industryapp;Password=<DB_PASSWORD>"
docker compose exec -T db psql -U industryapp -d industryapp < database/reference-data.sql
```

4. Uygulama: `docker compose up -d api web`. `https://<alan-adı>/health` `Healthy` dönmeli; Caddy sertifikayı Let's Encrypt'ten kendisi alır.
5. İlk admin: uygulamadan müşteri olarak kaydolun, `database/admin-bootstrap.sql` içindeki e-postayı düzenleyip çalıştırın, çıkış yapıp tekrar girin.
6. Sözleşme metinlerinin gerçek içeriğini `legal_documents.body` alanlarına girin.
7. Gece yedeği: `deploy/backup.sh` dosyasını cron ile her gece 03:00'te çalıştırın; yayına almadan önce bir yedeği `deploy/restore-check.sh` ile ayrı veritabanına geri yükleyerek deneyin.
8. Güncelleme: `git pull` → yeni migration varsa 3. adımdaki `efbundle` komutu → `docker compose up -d --build api web`.

Üretimde kayıt/giriş sınırı dakikada 3/5, fotoğraf yükleme kullanıcı başına dakikada 30'dur; `X-Forwarded-For` başlığına yalnızca Docker ağından (`ForwardedHeaders:KnownNetworks`) güvenilir. SMTP erişilemezse uygulama içi bildirimler sürer, e-postalar `notification_deliveries` tablosunda `Failed` / `CircuitOpen` olarak görünür ve yönetim panelindeki "Başarısız bildirim" kartı artar.

## Klasör yapısı

```
IndustryApp/
├── database/
│   ├── reference-data.sql        → roller, araç türleri, 3 seviyeli hasar ağacı, sözleşmeler (tekrar çalıştırılabilir)
│   ├── admin-bootstrap.sql       → ilk admin'e rol atama
│   ├── initial.sql               → Initial migration'ın SQL çıktısı (DDL karşılaştırması için)
│   └── dev/                      → yalnızca yerel betikler (*.local.sql repoya girmez; v1.0'da paylaşılan betik yok)
├── deploy/                       → Caddyfile, üretim .env şablonu, gece yedeği ve yedek doğrulama betikleri
├── docs/
│   ├── PA1/  PA2/  PA3/          → ödev teslimleri
│   └── diagrams/
├── src/
│   ├── backend/
│   │   ├── IndustryApp.sln
│   │   ├── Directory.Build.props → net8.0, Nullable, TreatWarningsAsErrors
│   │   ├── IndustryApp.Domain/          → entity'ler, durum makinesi, desen sınıfları, domain olayları (hiçbir projeye bağlı değil)
│   │   ├── IndustryApp.Application/     → servis/repository/altyapı arayüzleri, Result, Options (→ Domain)
│   │   ├── IndustryApp.Infrastructure/  → EF Core + PostgreSQL, Identity, repository'ler, UnitOfWork, olay kuyruğu (→ Application)
│   │   ├── IndustryApp.WebApi/          → controller'lar, middleware, Program.cs (→ Application, Infrastructure yalnızca DI için)
│   │   └── tests/
│   │       ├── IndustryApp.UnitTests/         → veritabanısız (→ Domain, Application)
│   │       └── IndustryApp.IntegrationTests/  → gerçek PostgreSQL konteyneriyle (→ WebApi)
│   └── frontend/
│       └── industryapp-web/      → React 18 + TypeScript + Vite
├── docker-compose.yml            → db, api, web (üretim) + mailpit (yalnızca --profile dev)
├── .editorconfig
├── .gitignore
└── README.md
```

Her modülün (Accounts, Catalog, Reports, Matching, Offers, Contacts, Notifications, Admin) her katmanda aynı adlı bir klasörü vardır.

Desen sınıfları `// [UC-0n][PAT-0n.m] <Desen>` yorumuyla işaretlidir.

Çalışma kuralları:
- Branch: `uc-0n/<kısa-ad>` veya `infra/<kısa-ad>`
- Commit: `[UC-0n] <tür>: <açıklama>` (altyapı işlerinde `[INFRA]`)
- Her PR'ı yazmayan ekip üyesi inceler.
