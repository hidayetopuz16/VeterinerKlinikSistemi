using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IKlinikServisi _klinikServisi;

    public RandevuController(ApplicationDbContext context, IKlinikServisi klinikServisi)
    {
        _context = context;
        _klinikServisi = klinikServisi;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole("Admin");
    private bool IsVet => User.IsInRole("Veteriner");

    public async Task<IActionResult> Index()
    {
        var query = _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (IsAdmin)
        {
            // Admin tüm randevuları görür
        }
        else if (IsVet)
        {
            var vet = await _context.Veterinerler.FirstOrDefaultAsync(v => v.UserId == CurrentUserId);
            query = vet != null
                ? query.Where(r => r.VeterinerId == vet.Id)
                : query.Where(r => false);
        }
        else
        {
            query = query.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == CurrentUserId);
        }

        var liste = await query.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
        return View(liste);
    }

    private async Task FormListeleriniDoldurAsync()
    {
        var hayvanQuery = _context.EvcilHayvanlar.AsQueryable();
        if (!IsAdmin && !IsVet)
            hayvanQuery = hayvanQuery.Where(e => e.SahipId == CurrentUserId);

        ViewBag.Hayvanlar = new SelectList(await hayvanQuery.ToListAsync(), "Id", "Ad");
        ViewBag.Hizmetler = new SelectList(await _context.Hizmetler.ToListAsync(), "Id", "Ad");
        ViewBag.Veterinerler = new SelectList(await _context.Veterinerler.ToListAsync(), "Id", "AdSoyad");
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        await FormListeleriniDoldurAsync();
        return View(new RandevuOlusturDto { BaslangicZamani = DateTime.Today.AddDays(1).AddHours(10) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuOlusturDto dto)
    {
        if (dto.EvcilHayvanId <= 0 || dto.VeterinerId <= 0 || dto.HizmetId <= 0)
        {
            ModelState.AddModelError(string.Empty, "Evcil hayvan, hizmet ve veteriner seçimi zorunludur.");
        }

        if (!ModelState.IsValid)
        {
            await FormListeleriniDoldurAsync();
            return View(dto);
        }

        var sonuc = await _klinikServisi.RandevuOlusturAsync(dto, CurrentUserId, IsAdmin || IsVet);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await FormListeleriniDoldurAsync();
            return View(dto);
        }

        TempData["Mesaj"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu yeniDurum, string? muayeneNotu)
    {
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu == null) return NotFound();

        if (IsVet && !IsAdmin)
        {
            var vet = await _context.Veterinerler.FirstOrDefaultAsync(v => v.UserId == CurrentUserId);
            if (vet == null || randevu.VeterinerId != vet.Id)
                return Forbid();
        }

        if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.Reddedildi)
        {
            TempData["Hata"] = $"'{randevu.Durum}' durumundaki bir randevunun durumu değiştirilemez.";
            return RedirectToAction(nameof(Index));
        }

        if (randevu.Durum == RandevuDurumu.Bekliyor && yeniDurum == RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Bekleyen bir randevu onaylanmadan doğrudan tamamlandı olarak işaretlenemez.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = yeniDurum;
        if (!string.IsNullOrWhiteSpace(muayeneNotu))
            randevu.MuayeneNotu = muayeneNotu.Trim();

        await _context.SaveChangesAsync();
        TempData["Mesaj"] = $"Randevu durumu '{yeniDurum}' olarak güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id, string? iptalNedeni)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();

        bool sahipMi = randevu.EvcilHayvan != null && randevu.EvcilHayvan.SahipId == CurrentUserId;
        bool yetkiliVetMi = false;
        if (IsVet && !IsAdmin)
        {
            var vet = await _context.Veterinerler.FirstOrDefaultAsync(v => v.UserId == CurrentUserId);
            yetkiliVetMi = vet != null && randevu.VeterinerId == vet.Id;
        }

        if (!IsAdmin && !yetkiliVetMi && !sahipMi)
            return Forbid();

        if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.Reddedildi)
        {
            TempData["Hata"] = "Tamamlanmış veya zaten iptal/reddedilmiş randevular iptal edilemez.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = RandevuDurumu.Reddedildi;
        var notEk = string.IsNullOrWhiteSpace(iptalNedeni) ? "İptal edildi." : $"İptal nedeni: {iptalNedeni.Trim()}";
        randevu.MuayeneNotu = string.IsNullOrWhiteSpace(randevu.MuayeneNotu)
            ? notEk
            : $"{randevu.MuayeneNotu} | {notEk}";

        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu başarıyla iptal edildi.";
        return RedirectToAction(nameof(Index));
    }
}
