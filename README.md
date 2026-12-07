# HRBackend

HR projesinin backend reposu: **.NET 10 API + Microsoft SQL Server + Apache Kafka** ve tüm yerel Docker altyapısı (`compose.yaml`).

**Backend ve frontend ayrı repolardır.** React/TypeScript arayüzü [HRFrontend](https://github.com/muratcandongel-5957/HRFrontend) reposundadır. Tam Docker kurulumu `web` container'ını bu reponun yanındaki `../HRFrontend` klasöründen derler; farklı bir yol için `.env` içinde `HR_FRONTEND_PATH` ayarını değiştirin. İki repoyu yan yana klonlayın:

```powershell
git clone https://github.com/muratcandongel-5957/HRBackend.git
git clone https://github.com/muratcandongel-5957/HRFrontend.git
```

```text
React → Nginx → .NET 10 API → Kafka → BackgroundService → MSSQL
```

Kafka bu projenin kendi container'ında çalışır. Compose projesi `hr-project` adını kullanır; ağı, broker verisi, SQL Server verisi, topic ve consumer group bu projeye özeldir. Başka bir uygulamanın broker'ı, Docker ağı veya veritabanıyla bağlantı kurulmaz. Kafka KRaft modunda çalışır; ZooKeeper gerekmez.

## Hızlı başlangıç

Gereksinimler: Linux container modunda çalışan Docker Desktop, Docker Compose ve PowerShell 7. Tüm servisleri Docker'da çalıştırmak için bilgisayarda .NET SDK veya Node.js kurulumu gerekmez.

Proje kökünde:

```powershell
.\scripts\Start.ps1
.\scripts\Test-Stack.ps1
```

Başlatma script'i ilk çalıştırmada rastgele bir MSSQL parolasıyla `.env` oluşturur, imajları derler ve servislerin hazır olmasını bekler. Mevcut `.env` dosyasını değiştirmez. İlk imaj indirmeleri bağlantı hızına göre uzun sürebilir.

| Servis | Yerel adres |
| --- | --- |
| React arayüz | http://localhost:5185 |
| API | http://localhost:5085 |
| API OpenAPI belgesi | http://localhost:5085/openapi/v1.json |
| Hazır olma kontrolü | http://localhost:5085/health/ready |
| SQL Server | `localhost,14335` / veritabanı: `HRDb` / kullanıcı: `sa` |
| Kafka, bilgisayardan | `localhost:19095` |
| Kafka, Compose ağı içinde | `kafka:9092` |

Portlar `.env` dosyasında değiştirilebilir. Test script'ine değişen arayüz adresini `-BaseUrl` parametresiyle verin. SQL parolası `.env` içinde tutulur; bu dosya Git'e ve Docker build context'ine alınmaz. SQL Server ve Kafka verileri named volume'larda saklanır.

## Proje düzeni

```text
HR.sln
compose.yaml
src/
  backend/
    HR.Api/                  HTTP endpoint'leri, OpenAPI, health check
    HR.Infrastructure/       EF Core, migration, Kafka producer ve consumer
scripts/
  Initialize-Environment.ps1 Yerel .env oluşturur
  Start.ps1                  Tüm container'ları başlatır (web dahil, ../HRFrontend gerekir)
  Start-Api.ps1              API'yi bilgisayarda çalıştırır
  Test-Stack.ps1             HTTP → Kafka → MSSQL akışını doğrular
```

Henüz personel, izin, bordro veya kullanıcı/yetki modülü eklenmedi. Altyapı test mesajları `infra.ReceivedMessages` tablosuna kaydedilir. İş kuralları belirlendikçe ayrı modüller eklenecek.

## Kafka akışı

- Topic: `hr.infrastructure.probes.v1`; 3 partition, 7 gün saklama.
- Consumer group: `hr.infrastructure.probes.writer.v1`.
- Producer idempotence ve `acks=all` kullanır. HTTP `202`, mesajın Kafka tarafından kabul edildiğini gösterir; MSSQL kaydının tamamlandığını göstermez.
- Consumer veritabanı kaydından sonra offset commit eder. Hata durumunda consumer yeniden oluşturulur ve commit edilmemiş mesajdan devam eder. Mesaj kimliği primary key'dir; yeniden teslim aynı mesajı ikinci kez kaydetmez. Teslimat modeli **at least once**; Kafka ile SQL Server arasında dağıtık transaction yoktur.
- `GET /api/diagnostics/messages/{id}` kayıt tamamlanınca `200`, henüz kaydedilmemişse `404` döner. Liste endpoint'i son 20 kaydı verir.
- Geçersiz Kafka mesajı atlanmaz; 5 saniye arayla yeniden denenir ve loglanır. Bu başlangıç iskeletinde dead letter topic yoktur. İş modülleriyle birlikte yeniden deneme ve dead letter politikası netleştirilmeli.

## Yerel geliştirme

Gereksinimler: .NET 10 SDK veya daha yeni kararlı SDK. API projeleri `net10.0` hedefler; Docker derlemesi .NET 10 SDK kullanır. `global.json` bilgisayardaki daha yeni kararlı SDK'nın kullanılmasına izin verir.

Önce yalnızca altyapıyı başlatın:

```powershell
.\scripts\Initialize-Environment.ps1
docker compose up -d mssql kafka kafka-init
dotnet restore HR.sln
dotnet tool restore
.\scripts\Start-Api.ps1
```

Arayüzü geliştirme modunda çalıştırmak için HRFrontend reposunun README dosyasına bakın. Bu bilgisayardaki Windows uygulama denetimi yeni derlenen yerel .NET DLL'lerinin çalışmasını engellediğinden, doğrulama .NET 10 Linux container'larında yapılmıştır; burada API için tam Docker kurulumu kullanılabilir.

Frontend'in Vite sunucusu `5185` portundan `/api` ve `/health` isteklerini `5085` portundaki API'ye aktarır. API portunu değiştirirseniz HRFrontend'deki `vite.config.ts` proxy hedeflerini de güncelleyin. Tam Docker kurulumu açıksa aynı portta yerel süreç başlatmadan önce `docker compose stop web api` çalıştırın.

## Migration ve kontroller

```powershell
dotnet build HR.sln -c Release
dotnet tool run dotnet-ef migrations add MigrationAdi --project src/backend/HR.Infrastructure --startup-project src/backend/HR.Api --output-dir Persistence/Migrations
```

Docker geliştirme ortamında `Database__MigrateOnStartup=true` olduğundan mevcut migration'lar API başlamadan uygulanır. Yerel API script'i de aynı ayarı kullanır. Varsayılan uygulama ayarı `false` değerindedir; üretimde migration kontrollü bir dağıtım adımı olarak çalıştırılmalı.

`Test-Stack.ps1`; servis hazırlığını, React giriş sayfasını, Kafka'ya mesaj kabulünü, consumer'ın MSSQL'e kaydını, Türkçe karakterleri ve boş mesajın `400` ile reddini doğrular.

```powershell
docker compose ps
docker compose logs -f api
docker compose stop
docker compose up -d --wait
```

`docker compose down` container'ları ve proje ağını kaldırır; volume'ları korur. **`docker compose down -v` veritabanı ve Kafka verilerini siler.** Mevcut MSSQL volume'u korunurken `.env` parolasını değiştirmek SQL Server içindeki parolayı değiştirmez.

## Ortam sınırları

Bu kurulum yerel geliştirme içindir: SQL Server Developer edition, tek Kafka broker'ı, PLAINTEXT Kafka listener'ları, yerel SQL sertifikasına güven ve yalnızca loopback adreslerine açılan portlar kullanılır. OpenAPI ve mesaj test endpoint'leri sadece `Development` ortamında açıktır. İş modülleri eklenmeden önce kimlik doğrulama, yetkilendirme, uygulamaya özel SQL kullanıcısı, TLS/SASL, yedekleme ve üretim topolojisi yapılandırılmalı.

Resmi kaynaklar: [Apache Kafka Docker](https://kafka.apache.org/42/getting-started/docker/), [Confluent .NET client](https://docs.confluent.io/kafka-clients/dotnet/current/overview.html), [EF Core SQL Server](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/), [SQL Server container](https://learn.microsoft.com/en-us/sql/linux/install-upgrade/quickstart-install-docker?view=sql-server-ver17), [Vite](https://vite.dev/guide/).
