using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class HayvanController : Controller
{
    private readonly ApplicationDbContext _context;

    public HayvanController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole("Admin");
    private bool IsVet => User.IsInRole("Veteriner");

    public async Task<IActionResult> Index()
    {
        var query = _context.EvcilHayvanlar
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .AsQueryable();

        if (!IsAdmin && !IsVet)
        {
            // Üye yalnızca kendi evcil hayvanlarını görür
            query = query.Where(e => e.SahipId == CurrentUserId);
        }

        var liste = await query.OrderByDescending(e => e.Id).ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .Include(e => e.Randevular).ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan == null)
            return NotFound();

        if (!IsAdmin && !IsVet && hayvan.SahipId != CurrentUserId)
            return Forbid();

        return View(hayvan);
    }

    [HttpGet]
    public IActionResult Olustur()
    {
        return View(new EvcilHayvan { DogumTarihi = DateTime.Today.AddYears(-1), Kilo = 3.5m });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(EvcilHayvan model)
    {
        model.SahipId = CurrentUserId;
        ModelState.Remove(nameof(EvcilHayvan.SahipId));

        if (!ModelState.IsValid)
            return View(model);

        _context.EvcilHayvanlar.Add(model);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = $"{model.Ad} sisteme eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();
        if (!IsAdmin && !IsVet && hayvan.SahipId != CurrentUserId) return Forbid();
        return View(hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvan model)
    {
        if (id != model.Id) return BadRequest();
        var mevcut = await _context.EvcilHayvanlar.FindAsync(id);
        if (mevcut == null) return NotFound();
        if (!IsAdmin && !IsVet && mevcut.SahipId != CurrentUserId) return Forbid();

        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        if (!ModelState.IsValid)
            return View(model);

        mevcut.Ad = model.Ad;
        mevcut.Tur = model.Tur;
        mevcut.Irk = model.Irk;
        mevcut.DogumTarihi = model.DogumTarihi;
        mevcut.Kilo = model.Kilo;
        mevcut.FotografYolu = model.FotografYolu;

        await _context.SaveChangesAsync();
        TempData["Mesaj"] = $"{mevcut.Ad} bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();
        if (!IsAdmin && !IsVet && hayvan.SahipId != CurrentUserId) return Forbid();

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(int evcilHayvanId, string asiAdi, DateTime yapildigiTarih, DateTime? sonrakiDozTarihi, string? notlar)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
        if (hayvan == null) return NotFound();
        if (!IsAdmin && !IsVet && hayvan.SahipId != CurrentUserId) return Forbid();

        if (string.IsNullOrWhiteSpace(asiAdi))
        {
            TempData["Hata"] = "Aşı adı boş bırakılamaz.";
            return RedirectToAction(nameof(Detay), new { id = evcilHayvanId });
        }

        if (yapildigiTarih.Date > DateTime.Today)
        {
            TempData["Hata"] = "Aşı yapıldığı tarih bugünden ileri bir tarih olamaz.";
            return RedirectToAction(nameof(Detay), new { id = evcilHayvanId });
        }

        if (sonrakiDozTarihi.HasValue && sonrakiDozTarihi.Value.Date < yapildigiTarih.Date)
        {
            TempData["Hata"] = "Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.";
            return RedirectToAction(nameof(Detay), new { id = evcilHayvanId });
        }

        _context.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId,
            AsiAdi = asiAdi.Trim(),
            YapildigiTarih = yapildigiTarih,
            SonrakiDozTarihi = sonrakiDozTarihi,
            Notlar = notlar
        });
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Detay), new { id = evcilHayvanId });
    }
}
