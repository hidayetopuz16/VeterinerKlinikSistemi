using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class KlinikApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IKlinikServisi _klinikServisi;

    public KlinikApiController(ApplicationDbContext context, IKlinikServisi klinikServisi)
    {
        _context = context;
        _klinikServisi = klinikServisi;
    }

    // 1. Tüm veteriner hekimleri LINQ ile listeleme (DTO)
    [HttpGet("veterinerler")]
    [AllowAnonymous]
    public async Task<IActionResult> VeterinerleriGetir([FromQuery] string? uzmanlik = null)
    {
        var query = _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
            .ThenInclude(vh => vh.Hizmet)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            query = query.Where(v => v.UzmanlikAlani.ToLower().Contains(uzmanlik.Trim().ToLower()));
        }

        var liste = await query
            .Select(v => new
            {
                v.Id,
                v.AdSoyad,
                v.UzmanlikAlani,
                KlinikAdi = v.Klinik != null ? v.Klinik.Ad : string.Empty,
                Hizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList()
            })
            .ToListAsync();

        return Ok(liste);
    }

    // 2. Belirli tarihte ve hizmette uygun hekim ve boş saatleri getirme (200 / 400)
    [HttpGet("uygun-hekimler")]
    [AllowAnonymous]
    public async Task<IActionResult> UygunHekimleriGetir([FromQuery] int hizmetId, [FromQuery] DateTime? tarih = null)
    {
        if (hizmetId <= 0)
            return BadRequest(new { mesaj = "Geçerli bir hizmetId parametresi girilmelidir." });

        var hedefTarih = tarih?.Date ?? DateTime.Today;
        if (hedefTarih < DateTime.Today)
            return BadRequest(new { mesaj = "Geçmiş bir tarih için uygun hekim sorgulanamaz." });

        var sonuc = await _klinikServisi.UygunSaatleriGetirAsync(hizmetId, hedefTarih);
        return Ok(sonuc);
    }

    // 3. Evcil hayvanın aşı geçmişi ve yaklaşan aşıları (Yetki kontrollü + 200 / 400 / 404)
    [HttpGet("asi-takvimi")]
    public async Task<IActionResult> AsiTakvimiGetir([FromQuery] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return BadRequest(new { mesaj = "hayvanAdi parametresi zorunludur." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        bool isAdminOrVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");

        var sonuc = await _klinikServisi.AsiTakviminiGetirAsync(hayvanAdi, userId, isAdminOrVet);
        if (!sonuc.Basarili)
            return NotFound(new { mesaj = sonuc.Mesaj });

        return Ok(sonuc.Veri);
    }

    // 4. Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ + DTO)
    [HttpGet("raporlar/hizmet-ciro")]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> HizmetCiroRaporu([FromQuery] DateTime? baslangic = null, [FromQuery] DateTime? bitis = null)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis.Value.Date < baslangic.Value.Date)
            return BadRequest(new { mesaj = "Bitiş tarihi başlangıç tarihinden önce olamaz." });

        var bitisFiltre = bitis?.Date.AddDays(1).AddTicks(-1);
        var rapor = await _klinikServisi.HizmetCiroRaporuGetirAsync(baslangic, bitisFiltre);
        return Ok(rapor);
    }

    // 5. Yeni randevu oluşturma (201 Created / 400 BadRequest)
    [HttpPost("randevular")]
    public async Task<IActionResult> RandevuOlustur([FromBody] RandevuOlusturDto dto)
    {
        if (dto == null || dto.EvcilHayvanId <= 0 || dto.VeterinerId <= 0 || dto.HizmetId <= 0)
            return BadRequest(new { mesaj = "EvcilHayvanId, VeterinerId ve HizmetId zorunludur." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        bool isAdminOrVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");

        var sonuc = await _klinikServisi.RandevuOlusturAsync(dto, userId, isAdminOrVet);
        if (!sonuc.Basarili || sonuc.Veri == null)
            return BadRequest(new { mesaj = sonuc.Mesaj });

        return CreatedAtAction(nameof(VeterinerleriGetir), new { id = sonuc.Veri.Id }, new
        {
            sonuc.Mesaj,
            randevuId = sonuc.Veri.Id,
            durum = sonuc.Veri.Durum.ToString(),
            baslangicZamani = sonuc.Veri.BaslangicZamani,
            bitisZamani = sonuc.Veri.BitisZamani,
            ucret = sonuc.Veri.Ucret
        });
    }
}
