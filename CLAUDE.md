# HRBackend — Claude Code proje rehberi

Bu proje 27 Kasım 2026'da ChatGPT Codex Desktop'ta tek klasör (`İK Projesi`, sonra `C:\Projeler\HR`) olarak kuruldu. 7 Aralık 2026'da frontend ve backend ayrı repolara bölündü. Claude Code buradan devam eder.

## Proje
- Bu repo: `C:\Projeler\HRBackend` → https://github.com/muratcandongel-5957/HRBackend (public, dal `main`)
- Kardeş repo (React arayüz): `C:\Projeler\HRFrontend` → https://github.com/muratcandongel-5957/HRFrontend. Frontend işi orada yapılır ve oranın `CLAUDE.md` dosyası geçerlidir.
- Eski birleşik klasör `C:\Projeler\HR` (git geçmişi yoktu; `.artifacts` altında taşıma/yeniden adlandırma yedekleri duruyor). Artık geliştirilmiyor.
- ETicaret projesinden tamamen bağımsız. Kafka, MSSQL ve Docker ağı bu projeye özel.
- Şu an altyapı iskeleti aşamasında. İş özellikleri (personel, izin, bordro, kullanıcı/yetki) henüz eklenmedi.

## Mimari
- **.NET 10 API.** Solution `HR.sln` (**.sln kullan, .slnx değil**). Projeler `src/backend/HR.Api`, `src/backend/HR.Infrastructure`.
- **Veritabanı:** MSSQL, `HRDb`. EF Core migration'ları `HR.Infrastructure/Persistence/Migrations`.
- **Mesaj kuyruğu:** Kafka (KRaft), ayrı container. Topic `hr.infrastructure.probes.v1` (3 partition), consumer group `hr.infrastructure.probes.writer.v1`.
- Doğrulama akışı: React → Nginx → API → Kafka → consumer → MSSQL (`infra.ReceivedMessages`). Consumer kaydı yazdıktan sonra offset'i ilerletir; aynı mesaj kimliği ikinci kez kaydedilmez.

## Altyapı
- `compose.yaml` (proje adı `hr-project`): `mssql` (`localhost,14335`), `kafka` (`localhost:19095`), `kafka-init`, `api` (`localhost:5085`), `web` (`localhost:5185`).
- `web` servisi `${HR_FRONTEND_PATH:-../HRFrontend}` klasöründen derlenir; iki repo yan yana olmalı.
- Sırlar `.env` içinde (git dışı): MSSQL parolası. `scripts/Initialize-Environment.ps1` oluşturur.
- `scripts/Start.ps1` tüm stack'i kurar, `scripts/Test-Stack.ps1` uçtan uca doğrular.

## Bu makinede bilinen kısıtlar
- **Smart App Control açık** ve kapatılmayacak. Yeni derlenen .NET DLL'leri Windows'ta çalışmıyor. `dotnet ef`, testler ve API'yi Docker Linux container'ında çalıştır (`.tools/GenerateMigrations.Dockerfile`, git dışı).
- `gh` CLI kurulu değil. `npm` PATH'te değil.
- Docker Desktop kapalıysa önce başlat.

## Açık konu
- Eski `ik-project_mssql-data` ve `ik-project_kafka-data` Docker volume'ları kullanılmıyor, yedek olarak duruyor. Silme geri alınamaz; **kullanıcı onayı olmadan silme.**

## Çalışma kuralları (kullanıcının tercihleri)
- Yanıtlar Türkçe; kısa, sonuç odaklı özet.
- **Commit/push yalnızca kullanıcı açıkça söyleyince.** `.env` asla commit'e girmez.
- Bir özellik ekleyince ilgili UI tarafını da (HRFrontend) bağla.
- Her değişiklikten sonra backend derlemesi ve mümkünse Docker'da uçtan uca akış doğrulaması.
- Geri alınamaz işlemler için önce onay iste.
