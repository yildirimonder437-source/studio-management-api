# Studio Management API — Yazılım Mimarisi Dönem Projesi

Pilates / yoga stüdyosu için **.NET 10 Web API**. Üyeleri, salonları, eğitmenleri, ders türlerini, ders programını, üye–oturum kayıtlarını, aidatları ve tahsilat raporlarını yönetir. Veriler **Supabase PostgreSQL** veritabanında kalıcı tutulur. React arayüzü veritabanına doğrudan değil, yalnızca bu API üzerinden erişir.

> İki repo birlikte çalışır: UI `http://localhost:5173`, API `http://localhost:5050`.

## Repolar

| | Bu proje (benim repom) | Başlangıç reposu (ders için verilen) |
|---|---|---|
| **API** | [yildirimonder437-source/studio-management-api](https://github.com/yildirimonder437-source/studio-management-api) | [goncakoprulu/studio-management-api](https://github.com/goncakoprulu/studio-management-api) |
| **UI** | [yildirimonder437-source/studio-management-ui-proje](https://github.com/yildirimonder437-source/studio-management-ui-proje) | [goncakoprulu/studio-management-starter](https://github.com/goncakoprulu/studio-management-starter) |

---

## 1. Mimari

```text
React (UI)  ──HTTP/JSON──►  Controller  ──►  Service  ──►  IStudioRepository  ──►  Supabase PostgreSQL
                             (HTTP + durum kodu) (iş kuralı)    (sözleşme)            (PostgresStudioRepository)
                                                                      └─► MockStudioRepository (bellek, test/ders modu)
```

| Katman | Görevi | Örnek |
|---|---|---|
| **Controllers/** | İsteği alır, DTO doğrulamasını tetikler, uygun HTTP kodunu döndürür (200/201/204). İş kuralı içermez. | `RoomsController.Delete` → `service.DeleteRoom(id)` → `204 NoContent` |
| **Services/** | İş kurallarını uygular, hatalı durumda istisna fırlatır. | `CatalogService.DeleteRoom`: salona bağlı oturum varsa `BusinessRuleException` |
| **Repositories/** | Yalnızca veri erişimi (parametreli SQL). | `PostgresStudioRepository.DeleteRoom` → `DELETE FROM studio.rooms WHERE id = @id` |
| **Models/** | Veritabanı kayıtları (`record`) | `Room`, `SessionBooking`, `MembershipDue` |
| **DTOs/** | İstemciye giden/gelen JSON sözleşmesi + `[Required]`, `[Range]` doğrulamaları | `RoomRequest`, `CollectionReportDto` |
| **ApiExceptionFilter** | İstisnaları tek yerde HTTP yanıtına çevirir | 400 / 404 / 409 / 503 |

**Hata → HTTP eşlemesi** (`Controllers/ApiExceptionFilter.cs`):

| İstisna | HTTP | Ne zaman? |
|---|---|---|
| `ValidationException` / DTO doğrulaması | **400 Bad Request** | Boş ad, negatif tutar, hatalı dönem (`2026-13`) |
| `KeyNotFoundException` | **404 Not Found** | Silinmiş / olmayan kayıt |
| `BusinessRuleException` | **409 Conflict** | Salona bağlı oturum var, oturum dolu, üye zaten kayıtlı, aynı saatte salon/eğitmen dolu |
| `PostgresException 23503 / 23505` | **409 Conflict** | Veritabanı yabancı anahtar / tekillik koruması (ikinci güvenlik katmanı) |
| Diğer `NpgsqlException` | **503** | Veritabanına ulaşılamadı |

### Bir isteğin yolu: `DELETE /api/rooms/deleteRoom/1`

1. **Controller** — `RoomsController.Delete(int id)` adresteki `1` değerini alır, `service.DeleteRoom(id)` çağırır. Karar vermez.
2. **Service** — `CatalogService.DeleteRoom` salonu bulur (yoksa `KeyNotFoundException` → 404), bağlı oturumları sayar. Oturum varsa `BusinessRuleException` fırlatır (→ 409) ve repository'deki silme **hiç çağrılmaz**.
3. **Repository** — `PostgresStudioRepository.DeleteRoom` parametreli SQL'i çalıştırır: `DELETE FROM studio.rooms WHERE id = @id`.
4. **Veritabanı** — satır silinir. `sessions.room_id → rooms.id` yabancı anahtarı ikinci güvenlik katmanıdır.
5. **Yanıt** — Controller `204 No Content` döner; hata varsa `ApiExceptionFilter` istisnayı JSON hata yanıtına (`ProblemDetails`) çevirir.

---

## 2. Çalıştırma

Ön koşul: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (veya .NET 10 destekli Visual Studio).

Kodun güncel hâli `developer` dalındadır.

```sh
git clone -b developer https://github.com/yildirimonder437-source/studio-management-api.git
cd studio-management-api
dotnet restore
dotnet build
dotnet run --launch-profile http
```

- API: **http://localhost:5050**
- Swagger: **http://localhost:5050/swagger/index.html** (yalnızca `Development` ortamında)
- Visual Studio: `StudioManagement.csproj` → `http` profili → ▶

Swagger'da her endpoint'in altında açıklaması (XML yorumları) ve dönebileceği durum kodları (204/400/404/409) görünür.

---

## 3. Supabase bağlantısı

### 3.1 Şemayı kurun (Supabase → SQL Editor, sırasıyla)

| Dosya | İçerik |
|---|---|
| `database/01_schema.sql` | `studio` şeması, tablolar, `studio_backend` rolü, RLS |
| `database/02_seed.sql` | Sentetik örnek veri (3 salon, 4 eğitmen, 12 üye...) |
| `database/03_proje_gelistirmeleri.sql` | **Proje eklemesi:** `rooms.capacity`, `membership_dues.paid_on`, `session_bookings` tablosu, rapor indeksleri, silme/ekleme yetkileri |

`03` dosyası tekrar çalıştırılabilir. Çalıştırılmazsa API açılışta “şema doğrulanamadı” hatası verir (eksik kolon sessizce geçmez).

### 3.2 Bağlantı bilgisini ayarlayın (repoya yazılmaz)

Supabase → **Project Settings → Database → Connection string** (Session pooler, port 5432) değerini alın. Proje klasöründe:

```sh
dotnet user-secrets set "Storage:Provider" "Postgres"
dotnet user-secrets set "ConnectionStrings:StudioDatabase" "Host=<pooler-host>;Port=5432;Database=postgres;Username=<kullanici>;Password=<parola>;SSL Mode=Require"
```

> Parola ve bağlantı bilgisi `appsettings.json`'a veya README'ye **yazılmaz**; user-secrets yalnızca sizin bilgisayarınızda durur.
> `Storage:Provider` ayarlanmazsa API **bellek (Memory)** modunda açılır: veriler API yeniden başlayınca sıfırlanır.

### 3.3 Tablolar ve ilişkiler

| Tablo | Bağlı olduğu tablolar (FK) | Kural |
|---|---|---|
| `rooms`, `trainers`, `lesson_types`, `members` | — | Ana tanım tabloları |
| `sessions` (ders programı) | `room_id → rooms`, `trainer_id → trainers`, `lesson_type_id → lesson_types` | Bir salonun / eğitmenin / ders türünün çok sayıda oturumu olabilir |
| ★ `session_bookings` (üye–oturum) | `session_id → sessions`, `member_id → members` | Çoka çok; `UNIQUE (session_id, member_id)` tekrar kaydı engeller |
| `enrollments` (üye–ders türü) | `member_id → members`, `lesson_type_id → lesson_types` | Çoka çok; birleşik birincil anahtar |
| `membership_dues` (aidat) | `member_id → members` | Birincil anahtar `(member_id, period)`: üye başına dönemde tek aidat. ★ `paid_on`: ödendiyse dolu, bekliyorsa boş (`CHECK`) |

Üye veya oturum silinirken bağlı kayıtlar aynı **transaction** içinde silinir; biri başarısız olursa hiçbiri silinmez.

### 3.4 Kalıcılık kontrolü

1. Swagger → `POST /api/members/createMember` → `{"name":"Test Üye"}` → **201**
2. Supabase → Table Editor → `studio.members` → kayıt görünür
3. API'yi durdurup yeniden başlatın → `GET /api/members/getMembers` → kayıt hâlâ listede

---

## 4. Endpoint listesi

İşlem adları URL'de açıkça yazılıdır (Network sekmesinde kolay bulunur). ★ = proje kapsamında eklendi.

### Üyeler — `MembersController` → `MemberService`
| Metot | Route | Açıklama |
|---|---|---|
| GET | `/api/members/getMembers` | Liste |
| GET | `/api/members/getMemberById/{id}` | Tek üye |
| POST | `/api/members/createMember` | Ekle → 201 |
| PUT | `/api/members/updateMember/{id}` | Ad güncelle |
| ★ DELETE | `/api/members/deleteMember/{id}` | **Kimlikle** siler → 204. Aynı adlı diğer üye etkilenmez |
| GET/PUT | `/api/members/getMemberLessons/{id}`, `updateMemberLessons/{id}` | Ders türü kayıtları |
| GET/PUT | `/api/members/getMemberMonthlyFee/{id}`, `updateMemberMonthlyFee/{id}` | Aylık aidat tanımı |
| GET/PUT | `/api/members/getMemberDue/{id}/{period}`, `updateMemberDue/{id}/{period}` | Dönem aidatı |

### Salonlar / Eğitmenler / Ders Türleri — `CatalogService`
| Metot | Route | Açıklama |
|---|---|---|
| GET | `/api/rooms/getRooms` | Kapasite ve bağlı oturum sayısıyla |
| ★ GET | `/api/rooms/getRoomById/{id}` | |
| ★ POST | `/api/rooms/createRoom` | `{"name":"Salon 4","capacity":10}` |
| ★ PUT | `/api/rooms/updateRoom/{id}` | Kapasite, kayıtlı üye sayısının altına düşürülemez (409) |
| ★ DELETE | `/api/rooms/deleteRoom/{id}` | **Bağlı oturum varsa 409** |
| ★ PUT | `/api/rooms/moveRoomSessions/{id}` | `{"targetRoomId":2}` — oturumları başka salona taşır (çakışma/kapasite kontrollü) |
| GET | `/api/trainers/getTrainers` | |
| ★ POST/PUT/DELETE | `/api/trainers/createTrainer`, `updateTrainer/{id}`, `deleteTrainer/{id}` | Oturumu olan eğitmen silinemez (409) |
| GET/PUT | `/api/trainers/getTrainerFee/{id}`, `updateTrainerFee/{id}` | Eğitmen ücreti |
| GET | `/api/lesson-types/getLessonTypes` | |
| ★ POST/PUT/DELETE | `/api/lesson-types/createLessonType`, `updateLessonType/{id}`, `deleteLessonType/{id}` | Oturumda veya üye kaydında kullanılıyorsa 409 |

### Ders Programı ve Ders Kayıtları — `SessionService`
| Metot | Route | Açıklama |
|---|---|---|
| GET | `/api/sessions/getTodaySessions`, `getSessions?date=&roomId=`, `getSessionById/{id}` | Doluluk (`capacity`, `bookedCount`) dahil |
| POST/PUT | `/api/sessions/createSession`, `updateSession/{id}` | ★ Aynı gün/saatte aynı salon veya eğitmen → 409 |
| ★ DELETE | `/api/sessions/deleteSession/{id}` | Oturum + o oturumun üye kayıtları silinir; üye/salon/eğitmen korunur |
| ★ GET | `/api/sessions/getSessionBookings/{id}` | Oturumun katılımcıları |
| ★ GET | `/api/sessions/getMemberBookings/{memberId}` | Üyenin oturumları |
| ★ POST | `/api/sessions/createSessionBooking` | `{"sessionId":1,"memberId":3}` — dolu / tekrar kayıt → 409 |
| ★ DELETE | `/api/sessions/deleteSessionBooking/{bookingId}` | **Yalnızca kayıt satırı** silinir; üye ve oturum korunur |

### Aidatlar — `DueService` ★
| Metot | Route | Açıklama |
|---|---|---|
| GET | `/api/dues/getDues?period=2026-12&status=all\|paid\|pending` | Takip listesi |
| POST | `/api/dues/createDue` | `{"memberId":3,"period":"2026-12","amount":1000,"isPaid":false}` — aynı dönem tekrar → 409 |
| PUT | `/api/dues/updateDueStatus/{memberId}/{period}` | `{"isPaid":true}` — ödendi yapılınca `paid_on` = bugün |
| DELETE | `/api/dues/deleteDue/{memberId}/{period}` | Hatalı aidatı siler |

### Raporlar — `ReportService` ★
| Metot | Route | Açıklama |
|---|---|---|
| GET | `/api/reports/getCollectionReport?date=2026-12-19` | Haftalık + aylık tahsilat, bekleyen aidat (**ayrı alanlar**) |
| GET | `/api/reports/getMonthlyReport?months=6` | Son N ayın dökümü |

---

## 5. Rapor hesaplama yöntemi (performans kararı)

- **Tahsilat** = `is_paid = true` olan aidatların, **ödeme tarihi (`paid_on`)** seçilen hafta / ay içinde olanlarının toplamı.
- **Bekleyen** = `is_paid = false` olan tüm aidatların toplamı. İki değer **birbirine eklenmez**.
  - Örnek: biri ödenmiş, biri bekleyen iki adet 1.000 TL aidat → **Tahsilat 1.000 TL**, **Bekleyen 1.000 TL**.
- Hafta Pazartesi–Pazar, saat dilimi `Europe/Istanbul` (`StudioClock`).
- **Neden SQL'de?** Tüm aidat satırlarını API'ye çekip C#'ta toplamak kayıt sayısı arttıkça yavaşlar. `PostgresStudioRepository.GetCollectionTotals` tek sorguda `SUM(...) FILTER (WHERE ...)` ile 6 sayı döndürür. `03` dosyasındaki kısmi indeksler (`paid_on WHERE is_paid`, `period WHERE NOT is_paid`) taranan satırı azaltır.

---

## 6. Hazır gelen / değiştirilen / eklenen

**Başlangıç reposu:** [goncakoprulu/studio-management-api](https://github.com/goncakoprulu/studio-management-api) (ders için verilen başlangıç projesi). İlk commit (`first commit`) başlangıç hâlidir; sonraki commit'ler `developer` dalındaki geliştirmelerimdir.

| | Dosyalar |
|---|---|
| **Hazır geldi (değiştirilmedi)** | `DashboardService`, `StudioClock`, `Models/Member, Trainer, LessonType, Session, Enrollment`, `DTOs/MemberDtos`, `DashboardSummaryDto`, `database/01_schema.sql`, `02_seed.sql`, `Dockerfile` |
| **Değiştirildi** | `Program.cs` (yeni servis kayıtları, CORS'a DELETE, Swagger XML açıklamaları), `ApiExceptionFilter` (409 eşlemeleri), `IStudioRepository` + iki repository (yeni metotlar), `CatalogService`, `SessionService`, `MemberService`, `InputRules`, tüm Controller'lar (yeni endpoint'ler, `ProducesResponseType`), `Models/Room` (+Capacity), `Models/MembershipDue` (+PaidOn), `DTOs/CatalogDtos`, `DTOs/SessionDtos`, `StudioManagement.csproj` (XML dokümantasyon) |
| **Yeni eklendi** | `DuesController`, `ReportsController`, `DueService`, `ReportService`, `BusinessRuleException`, `Models/SessionBooking`, `Models/ReportTotals`, `DTOs/DueDtos`, `DTOs/ReportDtos`, `database/03_proje_gelistirmeleri.sql` |

**Kendi eklediğim iş kuralları:** salona/eğitmene/ders türüne bağlı kayıt varken silmeyi engelleme · oturumları başka salona toplu taşıma · aynı saatte salon/eğitmen çakışması · salon kapasitesi ve doluluk · tekrar kayıt engeli · ödeme tarihli aidat takibi · SQL tarafında toplanan tahsilat raporu.

### Dal (branch) ve pull request akışı

| Dal | İçerik |
|---|---|
| `main` | Ders için verilen başlangıç projesi |
| `developer` | Benim geliştirmelerim; her özellik ayrı ve ne yaptığını anlatan bir commit |

Geliştirmeler `developer` dalında commit edildi, çalıştığı doğrulandıktan sonra `developer → main` pull request'i açıldı. Yalnızca benim eklediğim kodu görmek için PR'daki **Files changed** sekmesine bakılabilir.

---

## 7. Proje yapısı

```text
Controllers/   HTTP katmanı (+ ApiExceptionFilter)
Services/      İş kuralları (Catalog, Session, Member, Due, Report) + InputRules, BusinessRuleException
Repositories/  IStudioRepository, PostgresStudioRepository (Supabase), MockStudioRepository (bellek)
Models/        Veritabanı kayıtları
DTOs/          JSON sözleşmeleri ve doğrulama kuralları
database/      01 şema, 02 örnek veri, 03 proje geliştirmeleri
Program.cs     DI, depolama seçimi, CORS, Swagger
```
