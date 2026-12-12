# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası:** B231200015
- **Adı Soyadı:** HİDAYET OPUZ
- **Ders Grubu:** A GRUBU
- **GitHub Bağlantısı:** https://github.com/hidayetopuz16/VeterinerKlinikSistemi
- **Canlı Demo:** https://veterinerkliniksistemi.onrender.com

## Proje Hakkında
Bu proje, veteriner kliniklerinin çalışma saatlerini ve hizmetlerini, veteriner hekimlerin uzmanlık ve müsaitlik durumlarını, evcil hayvanların aşı ve muayene kayıtlarını, onaylı randevu süreçlerini ve rol bazlı kullanıcı yetkilerini yönetmek amacıyla geliştirilen bir ASP.NET Core MVC web uygulamasıdır. Sistem ayrıca LINQ tabanlı sorgular sunan bir REST API ve yapay zekâ asistanlarının (örneğin MCP Inspector / uyumlu istemciler) çağırabileceği araçlar sunan bir MCP (Model Context Protocol) sunucusu içerir.

## Kullanılan Teknolojiler
- .NET 11 / ASP.NET Core MVC
- C# ve Entity Framework Core (Code First, Migration, LINQ, SQLite)
- ASP.NET Core Identity (Admin, Veteriner, Üye rolleri)
- REST API ve MCP Sunucusu
- Docker (Dockerfile ve .dockerignore)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Yerelde Çalıştırma
`dotnet run`

## Geliştirme Durumu
- [x] İlk commit ve proje başlangıç dokümanı oluşturuldu
- [x] Proje iskeleti ve veritabanı modelleri (EF Core + SQLite)
- [x] Ortak servis katmanı ve rol bazlı yetkilendirme
- [x] MVC arayüzleri, CRUD işlemleri, tarih filtreleri ve doğrulamalar
- [x] REST API ve MCP sunucusu entegrasyonu ve tarih doğrulamaları
- [x] Docker konteyner yapılandırması (Dockerfile ve .dockerignore)
- [x] Canlı demo yayını (`https://veterinerkliniksistemi.onrender.com`)
- [ ] ER diyagramı, ekran görüntüleri ve repoyu Public'e alma
