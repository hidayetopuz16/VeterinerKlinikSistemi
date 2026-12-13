# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası, Adı Soyadı:** B231200015 - HİDAYET OPUZ
- **Ders Grubu:** A Grubu
- **GitHub Bağlantısı:** https://github.com/hidayetopuz16/VeterinerKlinikSistemi
- **Canlı Demo Bağlantısı:** https://veterinerkliniksistemi.onrender.com

---

## 1. Proje Tanıtımı

**Veteriner Kliniği Randevu ve Hasta Takip Sistemi**, veteriner kliniklerinin günlük operasyonlarını, hasta kayıtlarını ve randevu süreçlerini dijitalleştirmek amacıyla geliştirilmiş çok rollü bir **ASP.NET Core MVC** web uygulamasıdır.

### Temel Özellikler ve Rol Yetkileri
- **Admin Rolü:** Klinik bilgileri, hizmet tanımları (`SureDakika`, `Ucret`), veteriner hekim kayıtları ve haftalık müsaitlik dilimlerinin yönetimi; randevu onay/red süreçleri ve LINQ tabanlı tarih filtreli hizmet ciro raporları.
- **Veteriner Rolü:** Kendisine atanan randevuları görüntüleme, randevu durumunu güncelleme (`Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`) ve muayene notu ekleme.
- **Üye (Hayvan Sahibi) Rolü:** Evcil hayvan ve aşı kayıtlarını yönetme, uygun veteriner hekim ve müsait saatlere göre randevu oluşturma.
- **Randevu Çakışma ve Müsaitlik Doğrulaması:** Hizmet süresine (`SureDakika`) göre hekimin ilgili gündeki çalışma/müsaitlik aralığının ve mevcut randevularla zaman çakışmalarının servis katmanında (`KlinikServisi`) kontrol edilmesi.
- **REST API ve MCP Sunucusu:** Dış istemciler ve yapay zekâ araçları için JSON tabanlı REST API uçları (`/api/KlinikApi/...`) ve HTTP transport üzerinden çalışan MCP (Model Context Protocol) araç sunucusu (`/mcp`).

### Kullanılan Teknolojiler
- **.NET 11 & ASP.NET Core MVC (C#)**
- **Entity Framework Core** (Code First, Migration, LINQ) & **SQLite**
- **ASP.NET Core Identity** (Rol ve kimlik doğrulama)
- **ModelContextProtocol (.NET MCP Server & HTTP Transport)**
- **Bootstrap 5, HTML5, CSS3, JavaScript, jQuery**
- **Docker** (`Dockerfile`, `.dockerignore`) ve **Render** canlı dağıtımı

### Yerelde Çalıştırma ve Docker
```bash
git clone [https://github.com/hidayetopuz16/VeterinerKlinikSistemi.git](https://github.com/hidayetopuz16/VeterinerKlinikSistemi.git)
cd VeterinerKlinikSistemi
dotnet run
```

Docker ile çalıştırma:
```bash
docker build -t veteriner-klinik .
docker run -p 8080:8080 veteriner-klinik
```

---

## 2. Veritabanı Modeli ve ER Diyagramı

Veritabanı şeması **Entity Framework Core Code First** yaklaşımı ve `InitialCreate` migrasyonu ile oluşturulmuştur. Kullanıcı hesapları `ApplicationUser` (`AspNetUsers`) üzerinden yönetilir; evcil hayvan sahipliği `SahipId` ile, hekim hesap eşleşmesi ise `Veteriner.UserId` ile ilişkilendirilir.

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahip_olur (SahipId)"
    ApplicationUser |o--o| Veteriner : "hekim_hesabi (UserId)"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calistirir"
    Veteriner ||--o{ VeterinerHizmet : "verir"
    Hizmet ||--o{ VeterinerHizmet : "kapsar"
    Veteriner ||--o{ VeterinerMusaitlik : "musaitlik_tanımlar"
    EvcilHayvan ||--o{ AsiKaydi : "asi_gecmisi"
    EvcilHayvan ||--o{ Randevu : "randevu_alir"
    Veteriner ||--o{ Randevu : "muayene_eder"
    Hizmet ||--o{ Randevu : "randevu_hizmeti"

    ApplicationUser {
        string Id PK
        string AdSoyad
        string Email
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string CalismaSaatleri
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        int KlinikId FK
        string UserId FK
        string AdSoyad
        string UzmanlikAlani
    }
    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
        string Notlar
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

---

## 3. Ekran Görüntüleri

Canlı yayın ortamından (`https://veterinerkliniksistemi.onrender.com`) alınan arayüz akışları:

- **Ana Sayfa (Klinik Hizmetleri ve Veteriner Hekimler):** `docs/screenshots/ana-sayfa.png`
- **Yeni Hayvan Sahibi Kayıt Ekranı (`/Hesap/Kayit`):** `docs/screenshots/kayit-ekrani.png`
- **Admin Yönetim ve LINQ Hizmet Ciro Raporu Paneli (`/Admin`):** `docs/screenshots/admin-panel.png`
- **Veteriner Hekim Oturumu ve Yeni Randevu Oluşturma (`/Randevu/Olustur`):** `docs/screenshots/randevu-olustur.png`
- **Admin Oturumu Ana Sayfa Görünümü:** `docs/screenshots/admin-anasayfa.png`
- **Üye Oturumu ve Evcil Hayvan Ekleme Formu (`/Hayvan/Olustur`):** `docs/screenshots/hayvan-ekle.png`

---

## 4. REST API Uçları ve Örnek İstek / Cevap

API denetleyicisi `Controllers/Api/KlinikApiController.cs` altında `/api/KlinikApi` rotasında yayınlanır:

| Metot & Yol | Yetki | Açıklama |
| :--- | :--- | :--- |
| `GET /api/KlinikApi/veterinerler` | Herkes | Uzmanlık alanına (`?uzmanlik=...`) göre filtrelenebilen veteriner ve hizmet listesi (LINQ + DTO). |
| `GET /api/KlinikApi/uygun-hekimler` | Herkes | Belirtilen `hizmetId` ve `tarih` için uygun hekimleri ve müsait saat dilimlerini döndürür (`200` / `400`). |
| `GET /api/KlinikApi/asi-takvimi` | Oturumlu | `hayvanAdi` parametresine göre yetki kontrollü aşı geçmişi ve yaklaşan dozları döndürür (`200` / `400` / `404`). |
| `GET /api/KlinikApi/raporlar/hizmet-ciro` | `Admin`, `Veteriner` | İsteğe bağlı `baslangic` ve `bitis` tarih aralığına göre hizmet bazlı randevu sayısı ve ciro raporu (`200` / `400`). |
| `POST /api/KlinikApi/randevular` | Oturumlu | Müsaitlik ve çakışma kontrollerinden geçerek yeni randevu oluşturur (`201 Created` / `400 BadRequest`). |

### Örnek HTTP İsteği (`GET /api/KlinikApi/veterinerler`)

```http
GET /api/KlinikApi/veterinerler HTTP/1.1
Host: veterinerkliniksistemi.onrender.com
Accept: application/json
```

### Örnek HTTP Cevabı (`200 OK`)

```json
[
  {
    "id": 1,
    "adSoyad": "Dr. Elif Demir",
    "uzmanlikAlani": "Küçük Hayvan & Dahiliye",
    "klinikAdi": "PatiDost Veteriner Kliniği",
    "hizmetler": [
      "Genel Muayene",
      "Aşı Uygulaması",
      "Tıraş ve Bakım"
    ]
  }
]
```

---

## 5. MCP Araçları ve MCP İstemcisi Çağrı Ekran Görüntüsü

MCP araçları `McpTools/KlinikMcpTools.cs` sınıfında tanımlanmış olup `/mcp` uç noktası üzerinden sunulmaktadır:

- **`uygun_saatler`:** Belirli bir `hizmetId` ve `tarih` için müsait veteriner hekimleri ve boş randevu saatlerini listeler.
- **`asi_takvimi`:** Erişim yetkisi bulunan evcil hayvanın (`hayvanAdi`) geçmiş ve yaklaşan aşı kayıtlarını döndürür.
- **`randevu_olustur`:** Çakışma ve müsaitlik kontrollerini uygulayarak `Bekliyor` durumunda yeni randevu kaydı oluşturur.

### MCP İstemcisinden Araç Listeleme ve Çağrı Ekran Görüntüsü

![MCP İstemcisi Araç Listesi ve uygun_saatler Çağrısı](docs/mcp-client.png)
