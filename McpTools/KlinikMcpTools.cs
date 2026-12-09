using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.McpTools;

[McpServerToolType]
[Authorize]
public class KlinikMcpTools
{
    private readonly IKlinikServisi _klinikServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KlinikMcpTools(IKlinikServisi klinikServisi, IHttpContextAccessor httpContextAccessor)
    {
        _klinikServisi = klinikServisi;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih için boş olan veteriner hekimleri ve uygun randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID değeri")] int hizmetId,
        [Description("Tarih (YYYY-MM-DD formatında, boş bırakılırsa bugün)")] string? tarih = null)
    {
        DateTime hedefTarih = DateTime.Today;
        if (!string.IsNullOrWhiteSpace(tarih))
        {
            if (!DateTime.TryParse(tarih, out var parsed))
            {
                return JsonSerializer.Serialize(new { basarili = false, mesaj = "Geçersiz tarih formatı. Örnek: 2026-12-10" });
            }
            hedefTarih = parsed.Date;
        }

        if (hedefTarih < DateTime.Today)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Geçmiş bir tarih için uygun saat listelenemez.",
                tarih = hedefTarih.ToString("yyyy-MM-dd"),
                hizmetId
            }, new JsonSerializerOptions { WriteIndented = true });
        }

        var sonuc = await _klinikServisi.UygunSaatleriGetirAsync(hizmetId, hedefTarih);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            tarih = hedefTarih.ToString("yyyy-MM-dd"),
            hizmetId,
            uygunHekimler = sonuc
        }, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının erişim yetkisi bulunan evcil hayvanın geçmiş ve yaklaşan aşılarını döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (örneğin: Pamuk)")] string hayvanAdi)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        bool isAdminOrVet = user?.IsInRole("Admin") == true || user?.IsInRole("Veteriner") == true;

        var sonuc = await _klinikServisi.AsiTakviminiGetirAsync(hayvanAdi, userId, isAdminOrVet);
        if (!sonuc.Basarili)
        {
            return JsonSerializer.Serialize(new { basarili = false, mesaj = sonuc.Mesaj });
        }

        return JsonSerializer.Serialize(new { basarili = true, takvim = sonuc.Veri }, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Bekliyor durumunda yeni randevu oluşturur; çakışma veya müsaitlik sorunu varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan ID")] int evcilHayvanId,
        [Description("Veteriner hekim ID")] int veterinerId,
        [Description("Hizmet ID")] int hizmetId,
        [Description("Başlangıç zamanı (YYYY-MM-DDTHH:mm formatında)")] string baslangicZamani)
    {
        if (!DateTime.TryParse(baslangicZamani, out var baslangic))
        {
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Geçersiz tarih/saat formatı. Örnek: 2026-12-08T10:00" });
        }

        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        bool isAdminOrVet = user?.IsInRole("Admin") == true || user?.IsInRole("Veteriner") == true;

        var sonuc = await _klinikServisi.RandevuOlusturAsync(new RandevuOlusturDto
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangic
        }, userId, isAdminOrVet);

        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return JsonSerializer.Serialize(new { basarili = false, mesaj = sonuc.Mesaj });
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = sonuc.Mesaj,
            randevu = new
            {
                sonuc.Veri.Id,
                sonuc.Veri.EvcilHayvanId,
                sonuc.Veri.VeterinerId,
                sonuc.Veri.HizmetId,
                sonuc.Veri.BaslangicZamani,
                sonuc.Veri.BitisZamani,
                sonuc.Veri.Ucret,
                durum = sonuc.Veri.Durum.ToString()
            }
        }, new JsonSerializerOptions { WriteIndented = true });
    }
}
