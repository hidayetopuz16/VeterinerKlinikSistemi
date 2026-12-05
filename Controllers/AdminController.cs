using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IKlinikServisi _klinikServisi;

    public AdminController(ApplicationDbContext context, IKlinikServisi klinikServisi)
    {
        _context = context;
        _klinikServisi = klinikServisi;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        ViewBag.Hizmetler = await _context.Hizmetler.Include(h => h.Klinik).ToListAsync();
        ViewBag.Veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Musaitlikler)
            .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
            .ToListAsync();
        ViewBag.Rapor = await _klinikServisi.HizmetCiroRaporuGetirAsync();
        ViewBag.KlinikSecim = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad");
        ViewBag.VeterinerSecim = new SelectList(await _context.Veterinerler.ToListAsync(), "Id", "AdSoyad");
        ViewBag.HizmetSecim = new SelectList(await _context.Hizmetler.ToListAsync(), "Id", "Ad");
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetEkle(int klinikId, string ad, string? aciklama, int sureDakika, decimal ucret)
    {
        if (string.IsNullOrWhiteSpace(ad) || sureDakika < 5)
        {
            TempData["Hata"] = "Hizmet adı ve geçerli süre (en az 5 dk) zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var hizmet = new Hizmet
        {
            KlinikId = klinikId,
            Ad = ad.Trim(),
            Aciklama = aciklama,
            SureDakika = sureDakika,
            Ucret = ucret
        };
        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();

        var vetler = await _context.Veterinerler.Where(v => v.KlinikId == klinikId).ToListAsync();
        foreach (var v in vetler)
        {
            _context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = v.Id, HizmetId = hizmet.Id });
        }
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{hizmet.Ad} hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerEkle(int klinikId, string adSoyad, string uzmanlikAlani)
    {
        if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(uzmanlikAlani))
        {
            TempData["Hata"] = "Veteriner adı ve uzmanlık alanı zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var vet = new Veteriner
        {
            KlinikId = klinikId,
            AdSoyad = adSoyad.Trim(),
            UzmanlikAlani = uzmanlikAlani.Trim()
        };
        _context.Veterinerler.Add(vet);
        await _context.SaveChangesAsync();

        var hizmetler = await _context.Hizmetler.Where(h => h.KlinikId == klinikId).ToListAsync();
        foreach (var h in hizmetler)
        {
            _context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = vet.Id, HizmetId = h.Id });
        }
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{vet.AdSoyad} hekimi eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeSpan baslangicSaati, TimeSpan bitisSaati)
    {
        if (bitisSaati <= baslangicSaati)
        {
            TempData["Hata"] = "Bitiş saati başlangıç saatinden büyük olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        _context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
        {
            VeterinerId = veterinerId,
            Gun = gun,
            BaslangicSaati = baslangicSaati,
            BitisSaati = bitisSaati
        });
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = "Hekim müsaitlik saati eklendi.";
        return RedirectToAction(nameof(Index));
    }
}
