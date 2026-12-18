# Whiskers Veteriner — Randevu ve Hasta Takip Sistemi

**Öğrenci No:** B211210048\
**Ad Soyad:** Berkay Can\
**Ders:** Web Programlama · 2026-2027 Güz Dönemi\
**Ders Grubu:** 1A\
**GitHub:** https://github.com/ceksparov/VeterinerKlinigi

---

## 1. Proje Hakkında

Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevi.

ASP.NET Core MVC (.NET 10) ile geliştirilmiş, tek bir veteriner kliniği için randevu ve hasta takip sistemi:

- Klinik bilgileri, çalışma saatleri ve hizmetler (süre ve ücretleriyle) tanımlanır.
- Hekimler, uzmanlık alanları, verebildikleri hizmetler ve haftalık çalışma saatleriyle tanımlanır.
- Hayvan sahipleri üye olur, birden fazla evcil hayvan ekler, aşı kayıtlarını tutar.
- Üye; hayvanı, hizmeti, hekimi, tarihi ve saati seçerek randevu alır. Saat uygun değilse sistem nedenini söyler
  (hekim o saatte çalışmıyor, başka randevusu var, hizmet süresi aralığa sığmıyor vb.).
- Randevu **Bekliyor** olarak oluşur; admin veya ilgili hekim **onaylar / reddeder**. Hekim, onaylanan randevuya
  **muayene notu** girince randevu **Tamamlandı** olur.
- Admin panelinde özet sayılar, onay bekleyen randevular ve hizmetlere göre randevu sayısı / ciro raporu vardır.
- **REST API** üzerinden hekimler, uygun saatler, aşı takvimi, randevular ve ciro raporu JSON olarak alınabilir.
- **MCP sunucusu** sayesinde bir yapay zekâ asistanı (MCP istemcisi) kullanıcı adına
  "Pamuk'un bir sonraki aşısı ne zaman?" gibi soruları doğrudan bu uygulamadan cevaplayabilir ve randevu oluşturabilir.

## 2. Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core 10 (Code First, Migration), LINQ
- SQLite (veritabanı tek bir dosya: `veteriner.db`, kurulum gerektirmez)
- ASP.NET Core Identity (Admin, Veteriner, Uye rolleri)
- ModelContextProtocol.AspNetCore 2.4 (resmî MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation

## 3. Çalıştırma

.NET 10 SDK kurulu olmalı (Windows, macOS ve Linux'ta aynı şekilde çalışır).

```bash
git clone https://github.com/ceksparov/VeterinerKlinigi.git
cd VeterinerKlinigi
dotnet run --project VeterinerKlinigi
```

Tarayıcıda **http://localhost:5067** açılır. Uygulama ilk açılışta veritabanını kendisi oluşturur
(`Database.Migrate()`), rolleri, admin hesabını ve sunumda gösterilebilmesi için örnek verileri ekler.

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b211210048@sakarya.edu.tr | sau |
| Veteriner | elif.korkmaz@whiskers.com | sau |
| Veteriner | burak.aydin@whiskers.com | sau |
| Üye (hayvan sahibi) | uye@ornek.com | sau |

Örnek üyenin iki hayvanı (Pamuk, Karabaş), aşı kayıtları, bir tamamlanmış ve bir onay bekleyen randevusu vardır.
Yeni üyeler "Üye Ol" sayfasından kayıt olur ve otomatik olarak **Uye** rolünü alır.

## 4. Roller ve Yetkilendirme

| İşlem | Ziyaretçi | Üye | Veteriner | Admin |
|---|:-:|:-:|:-:|:-:|
| Hizmet ve hekim listesini görme | ✓ | ✓ | ✓ | ✓ |
| Evcil hayvan ekleme / düzenleme / silme | | kendi | | ✓ |
| Aşı kaydı ekleme / düzenleme / silme | | kendi hayvanı | hastası | ✓ |
| Randevu alma, bekleyen randevuyu değiştirme / iptal | | kendi | | ✓ |
| Randevu onaylama / reddetme, muayene notu | | | kendi randevusu | ✓ |
| Hizmet, hekim, çalışma saati, klinik bilgisi yönetimi | | | | ✓ |
| Admin paneli ve ciro raporu | | | | ✓ |

- Rol kontrolü controller'larda `[Authorize(Roles = ...)]` ile yapılır.
- **Kayıt düzeyinde kontrol** (`Data/ErisimUzantilari.cs`): bir kayıt her zaman
  `_db.EvcilHayvanlar.KullaniciyaGore(User).FirstOrDefaultAsync(h => h.Id == id)` şeklinde aranır. Üye adres
  çubuğunda id'yi başka birinin hayvanının id'siyle değiştirirse kayıt filtreden geçmez ve sayfa **404** döner.
  Aynı filtre REST API ve MCP araçlarında da kullanılır.
- Formlar entity değil **ViewModel** alır (over-posting önlenir; ör. hayvanın sahibi formdan değil, giriş yapan
  kullanıcıdan atanır). Tüm POST formlarında `[ValidateAntiForgeryToken]` vardır.

## 5. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibidir"
    AspNetUsers |o--o| Veteriner : "giriş hesabı"
    AspNetUsers ||--o| McpAnahtari : "MCP anahtarı"
    EvcilHayvan ||--o{ AsiKaydi : "aşı kayıtları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmet"
    Veteriner ||--o{ Musaitlik : "çalışma saatleri"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri (çoka-çok)"

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string Ad
        string Soyad
        string UzmanlikAlani
        string Telefon
        string Email
        string KullaniciId FK
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
    KlinikBilgisi {
        int Id PK
        string Ad
        string Adres
        time AcilisSaati
        time KapanisSaati
    }
    McpAnahtari {
        int Id PK
        string KullaniciId FK
        string AnahtarOzeti
    }
```

Notlar:
- **Veteriner ↔ Hizmet** çoka-çoktur; ara tablo (`VeterinerHizmetleri`) EF Core tarafından oluşturulur.
- **Randevu**, alındığı andaki süre ve ücreti kendi üzerinde saklar; hizmetin ücreti sonradan değişse bile eski
  randevunun ücreti ve ciro raporu değişmez. `Bitis` ayrıca saklanır; çakışma sorgusu doğrudan veritabanında çalışır.
- Randevusu olan hizmet, hekim veya hayvan silinemez (`DeleteBehavior.Restrict` ve silmeden önce kontrol).
- **Durum**: 0 Bekliyor, 1 Onaylandı, 2 Reddedildi, 3 Tamamlandı.

## 6. Proje Yapısı

```
VeterinerKlinigi/
├── Controllers/          MVC sayfaları (Hizmet, Veteriner, EvcilHayvan, AsiKaydi, Randevu, Admin, Hesap ...)
│   └── Api/              REST API controller'ları
├── Services/             İş kuralları: RandevuServisi, AsiServisi, RaporServisi
├── Mcp/                  MCP araçları (KlinikAraclari) ve MCP anahtarı doğrulayıcısı
├── Data/                 DbContext, migration'lar, SeedData, ErisimUzantilari (yetki filtreleri)
├── Models/               Entity sınıfları
├── ViewModels/           Form modelleri (…FormVM) ve doğrulama kuralları
├── Dtos/                 API'nin döndürdüğü veri sınıfları
├── Views/                Razor görünümleri
└── wwwroot/              CSS ve JavaScript
```

**İş kuralları tek yerde:** Randevu çakışma kontrolü, uygun saat hesabı ve randevu oluşturma
`Services/RandevuServisi.cs` içindedir. MVC sayfası (`RandevuController`), REST API (`RandevularApiController`)
ve MCP aracı (`randevu_olustur`) aynı metodu çağırır.

### Randevu kuralları (`RandevuServisi.UygunDegilseNedeniAsync`)

1. Hekim seçilen hizmeti veriyor olmalı.
2. Geçmiş bir tarih / saate randevu alınamaz.
3. Randevunun tamamı (başlangıç + **hizmet süresi**) hekimin o günkü çalışma aralıklarından birinin içinde olmalı.
4. Hekimin bekleyen veya onaylanmış başka bir randevusuyla çakışmamalı:
   `mevcut.Baslangic < yeni.Bitis && mevcut.Bitis > yeni.Baslangic`.
5. Aynı hayvanın aynı saatlerde başka bir randevusu olmamalı.

Kural bozulursa randevu oluşturulmaz ve kullanıcıya nedeni gösterilir (MVC'de formun üstünde, API'de 400 cevabında,
MCP'de araç sonucunda).

### Doğrulama

- Sunucu tarafı: DataAnnotations (`[Required]`, `[Range]`, `[StringLength]`, `[Compare]`, `[EmailAddress]`) ve iki alana
  birlikte bakan kurallar için `IValidatableObject` (ör. "sonraki doz tarihi yapıldığı tarihten sonra olmalı").
- İstemci tarafı: jQuery Validation Unobtrusive. Türkçe ondalık sayılar ("1250,50") için `wwwroot/js/dogrulama.js`.
- Kültür `tr-TR` olarak sabitlenmiştir; ücret ve kilo her bilgisayarda aynı okunur.

## 7. Ekran Görüntüleri

| | |
|---|---|
| **Ana sayfa** ![](docs/ekran/01-ana-sayfa.png) | **Randevu alma** (boş saatler REST API'den gelir) ![](docs/ekran/02-randevu-al.png) |
| **Çakışma uyarısı** ![](docs/ekran/03-cakisma-uyarisi.png) | **Evcil hayvan detayı ve aşı kayıtları** ![](docs/ekran/04-hayvan-detay.png) |
| **Üyenin randevuları** ![](docs/ekran/05-randevularim.png) | **Hekimin onay ekranı** ![](docs/ekran/06-hekim-onay.png) |
| **Admin paneli ve ciro raporu** ![](docs/ekran/07-admin-paneli.png) | **Hekim detayı ve çalışma saatleri** ![](docs/ekran/08-hekim-detay.png) |
| **Form doğrulama** ![](docs/ekran/09-dogrulama.png) | |

## 8. REST API

Bütün uçlar JSON döndürür ve entity yerine **DTO** kullanır. Giriş gerektiren uçlar iki şekilde kullanılabilir:
tarayıcıda giriş yapılmışsa çerezle, dışarıdan ise `Authorization: Bearer <MCP anahtarı>` başlığıyla
(anahtar "MCP Anahtarı" sayfasından alınır).

| Metot | Adres | Açıklama | Yetki | Durum kodları |
|---|---|---|---|---|
| GET | `/api/veterinerler?hizmetId=&uzmanlik=` | Hekimleri listeler, LINQ ile filtreler | herkes | 200 |
| GET | `/api/veterinerler/{id}` | Tek hekim | herkes | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Seçilen tarihte, seçilen hizmet için uygun hekimler ve boş saatler | herkes | 200, 400, 404 |
| GET | `/api/hayvanlar/asilar` | Kullanıcının bütün hayvanlarının aşı takvimi | giriş | 200, 401 |
| GET | `/api/hayvanlar/{id}/asilar` | Bir hayvanın aşı geçmişi ve yaklaşan aşıları | giriş (kendi hayvanı) | 200, 401, 404 |
| GET | `/api/randevular?durum=` | Kullanıcının randevuları | giriş | 200, 401 |
| GET | `/api/randevular/{id}` | Tek randevu | giriş | 200, 401, 404 |
| POST | `/api/randevular` | Randevu oluşturur ("Bekliyor") | giriş | 201, 400, 401 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro | Admin | 200, 400, 401, 403 |

### Örnek 1: Bir hayvanın aşı takvimi

```http
GET /api/hayvanlar/1/asilar
Authorization: Bearer vk_...
```

```json
{
  "hayvanId": 1,
  "hayvanAdi": "Pamuk",
  "tur": "Kedi",
  "gecmis": [
    { "asiAdi": "İç Parazit", "yapildigiTarih": "2026-10-17", "sonrakiDozTarihi": null },
    { "asiAdi": "Kuduz", "yapildigiTarih": "2026-07-17", "sonrakiDozTarihi": "2027-07-17" },
    { "asiAdi": "Karma Aşı", "yapildigiTarih": "2026-01-17", "sonrakiDozTarihi": "2027-01-06" }
  ],
  "yaklasan": [
    { "asiAdi": "Karma Aşı", "yapildigiTarih": "2026-01-17", "sonrakiDozTarihi": "2027-01-06" },
    { "asiAdi": "Kuduz", "yapildigiTarih": "2026-07-17", "sonrakiDozTarihi": "2027-07-17" }
  ]
}
```

Başka bir üyenin anahtarıyla aynı istek **404** döner.

### Örnek 2: Randevu oluşturma ve çakışma

```http
POST /api/randevular
Authorization: Bearer vk_...
Content-Type: application/json

{ "evcilHayvanId": 2, "hizmetId": 3, "veterinerId": 2, "baslangic": "2026-12-22T10:00" }
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5067/api/randevular/3

{ "id": 3, "evcilHayvan": "Karabaş", "hizmet": "Kısırlaştırma", "veteriner": "Dr. Burak Aydın",
  "baslangic": "2026-12-22T10:00:00", "bitis": "2026-12-22T11:30:00", "sureDakika": 90,
  "ucret": 6000.0, "durum": "Bekliyor" }
```

Aynı hekime 11:00'e yeni bir randevu istendiğinde, kısırlaştırma 90 dakika sürdüğü için çakışır:

```http
HTTP/1.1 400 Bad Request

{ "hata": "Dr. Burak Aydın 10:00 - 11:30 arasında başka bir randevuda. Lütfen başka bir saat seçin." }
```

## 9. MCP Sunucusu

Uygulama, `http://localhost:5067/mcp` adresinde bir MCP sunucusu (Streamable HTTP) çalıştırır.
Araçlar `Mcp/KlinikAraclari.cs` dosyasındadır ve MVC sayfalarıyla aynı servis katmanını kullanır.

| Araç | Ne yapar | Veri yazar mı |
|---|---|:-:|
| `hizmetleri_listele()` | Hizmetleri id, süre ve ücretleriyle listeler | |
| `uygun_saatler(hizmetId, tarih)` | O gün boş olan hekimleri ve saatleri listeler | |
| `asi_takvimi(hayvanAdi)` | Hayvanın geçmiş ve yaklaşan aşılarını döner | |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarih, saat)` | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar | ✓ |
| `randevularim()` | Kullanıcının yaklaşan randevularını listeler | |

**Yetkilendirme:** `/mcp` ucu `RequireAuthorization` ile korunur. MCP istemcileri tarayıcı çerezi taşımadığı için her
kullanıcı **MCP Anahtarı** sayfasından kişisel bir anahtar oluşturur ve istemciye
`Authorization: Bearer <anahtar>` başlığıyla verir. Veritabanında anahtarın kendisi değil SHA-256 özeti saklanır
(`Mcp/McpAnahtarDogrulayici.cs`). Araçlar yalnızca anahtarın sahibi olan kullanıcının verisini döndürür;
anahtarsız veya yanlış anahtarlı istekler **401** alır.

### MCP Inspector ile test

```bash
npx @modelcontextprotocol/inspector
```

Inspector'da **Transport Type:** Streamable HTTP, **URL:** `http://localhost:5067/mcp`,
**Authentication → Custom Headers:** `Authorization` = `Bearer <anahtar>` girilip **Connect**'e basılır.

`asi_takvimi("Pamuk")` çağrısı:

![MCP Inspector: asi_takvimi](docs/ekran/10-mcp-asi-takvimi.png)

`randevu_olustur` çağrısı; seçilen saat dolu olduğu için randevu oluşturulmadı ve nedeni açıklandı:

![MCP Inspector: randevu_olustur](docs/ekran/11-mcp-randevu-olustur.png)

### Masaüstü yapay zekâ asistanıyla kullanım

MCP destekleyen bir masaüstü asistanının ayar dosyasındaki `mcpServers` bölümüne `mcp-remote` köprüsüyle eklenebilir:

```json
{
  "mcpServers": {
    "veteriner-klinigi": {
      "command": "npx",
      "args": ["mcp-remote", "http://localhost:5067/mcp", "--header", "Authorization:${YETKI}"],
      "env": { "YETKI": "Bearer <anahtar>" }
    }
  }
}
```

## 10. Güvenlik Notları

- Depoda parola veya API anahtarı yoktur. SQLite bağlantı dizesi yalnızca dosya adıdır; veritabanı dosyası
  (`*.db`) `.gitignore` ile depoya gönderilmez.
- Kullanıcı şifreleri Identity tarafından hash'lenerek saklanır; MCP anahtarları SHA-256 özetiyle saklanır.
- Ödevde istenen `sau` şifresi kısa olduğu için Identity şifre kuralları `Program.cs`'te gevşetilmiştir.
