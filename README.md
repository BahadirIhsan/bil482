# bil482 – IndustryApp

BIL 482 Tasarım Desenleri dönem projesi · Ekip: Ömer Efe Öztürk, Bahadır İhsan Herdem, Doğukan Yıldırım

IndustryApp, kaza geçirmiş araç sahiplerini sanayi ustalarıyla buluşturan bir ters açık artırma pazaryeridir. Proje .NET 8 Web API ve React/TypeScript ile yazılmıştır. Güncel sürüm **v1.0 (PA3)**: dört use case ve yönetim akışı uçtan uca, yalnızca ekranlardan çalışır.

## İnceleyen için

| Ne | Nerede |
|----|--------|
| Proje, kurulum ve çalıştırma | [`IndustryApp/README.md`](IndustryApp/README.md) |
| Kaynak kod | [`IndustryApp/src/`](IndustryApp/src) |
| PA3 Software Design Document (v1.0) | [`IndustryApp/docs/PA3/SoftwareDesignDocument.pdf`](IndustryApp/docs/PA3/SoftwareDesignDocument.pdf) |
| PA3 test raporu | [`IndustryApp/docs/PA3/TestReport.xlsx`](IndustryApp/docs/PA3/TestReport.xlsx) |
| PA3 görev matrisi | [`IndustryApp/docs/PA3/TASK_MATRIX.md`](IndustryApp/docs/PA3/TASK_MATRIX.md) |
| PA2 SDD ve görev matrisi (UC-04, v0.2) | [`IndustryApp/docs/PA2/`](IndustryApp/docs/PA2) |
| PA1 dokümanları | [`IndustryApp/docs/PA1/`](IndustryApp/docs/PA1) |

## Use case'ler ve desenler

| Use case | Desenler |
|----------|----------|
| UC-01 Rol bazlı kayıt ve giriş | PAT-01.1 Factory Method (profil), PAT-01.2 Abstract Factory (rol paneli) |
| UC-02 Kaza raporu oluşturma | PAT-02.1 Builder, PAT-02.2 Composite (hasar ağacı), PAT-02.3 Decorator (görsel hattı), PAT-02.4 Adapter (dosya deposu) |
| UC-03 İş bildirimi ve teklif verme | PAT-03.1 Publish–Subscribe, PAT-03.2 Strategy (eşleştirme), PAT-03.3 Chain of Responsibility (filtreler), PAT-03.4 Decorator (fiyat), PAT-03.5 Adapter (bildirim kanalları), PAT-03.6 Circuit Breaker |
| UC-04 Teklif seçimi ve iletişim bilgisinin açılması | PAT-04.1 State, PAT-04.2 Command, PAT-04.3 Protection Proxy, PAT-04.4 Strategy (sıralama) |
| YA-01 Usta onayı ve katalog yönetimi | PAT-03.1, PAT-02.2 |
| Sistem geneli | PAT-X.1 Repository + Unit of Work, PAT-X.2 Singleton (DI) |

Desen sınıfları kodda `// [UC-0n][PAT-0n.m] <Desen>` yorumuyla ve Niyet / Neden / Kazanım / Metrik şablonuyla işaretlidir. İzlenebilirlik zinciri: `UC-0n → FR-0n.m → PAT-0n.m → kod → TC-0n.m.k → commit [UC-0n]`.

Testleri çalıştırmak için `cd IndustryApp/src/backend && dotnet test` yeterlidir (birim + entegrasyon). Entegrasyon testleri PostgreSQL 16 Testcontainer kullandığı için Docker açık olmalıdır.
