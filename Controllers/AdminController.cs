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

    public async Task<IActionResult> Index(DateTime? baslangic = null, DateTime? bitis = null, string? arama = null)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis.Value.Date < baslangic.Value.Date)
        {
            TempData["Hata"] = "Rapor bitiş tarihi başlangıç tarihinden önce olamaz.";
            baslangic = null;
            bitis = null;
        }

        var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
        var hizmetler = await _context.Hizmetler
            .Include(h => h.Klinik)
            .OrderBy(h => h.Klinik!.Ad)
            .ThenBy(h => h.Ad)
            .ToListAsync();
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Musaitlikler)
            .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        var randevular = await _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var q = arama.Trim().ToLowerInvariant();
            randevular = randevular.Where(r =>
                (r.EvcilHayvan?.Ad?.ToLowerInvariant().Contains(q) ?? false) ||
                (r.EvcilHayvan?.Sahip?.AdSoyad?.ToLowerInvariant().Contains(q) ?? false) ||
                (r.Veteriner?.AdSoyad?.ToLowerInvariant().Contains(q) ?? false) ||
                (r.Hizmet?.Ad?.ToLowerInvariant().Contains(q) ?? false)).ToList();
        }

        var rapor = await _klinikServisi.HizmetCiroRaporuGetirAsync(
            baslangic,
            bitis?.Date.AddDays(1).AddTicks(-1));

        ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
        ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");
        ViewBag.Arama = arama;
        ViewBag.Klinikler = klinikler;
        ViewBag.Hizmetler = hizmetler;
        ViewBag.Veterinerler = veterinerler;
        ViewBag.Randevular = randevular;
        ViewBag.ToplamHayvan = await _context.EvcilHayvanlar.CountAsync();
        ViewBag.Rapor = rapor;
        ViewBag.ToplamCiro = rapor.Sum(r => r.ToplamCiro);
        ViewBag.ToplamRandevu = rapor.Sum(r => r.ToplamRandevuSayisi);
        ViewBag.OnayliRandevu = rapor.Sum(r => r.OnayliVeyaTamamlananSayisi);
        ViewBag.KlinikSecim = new SelectList(klinikler, "Id", "Ad");
        ViewBag.VeterinerSecim = new SelectList(veterinerler, "Id", "AdSoyad");
        ViewBag.HizmetSecim = new SelectList(hizmetler, "Id", "Ad");
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetEkle(int klinikId, string ad, string? aciklama, int sureDakika, decimal ucret)
    {
        if (string.IsNullOrWhiteSpace(ad) || sureDakika < 5 || ucret < 0)
        {
            TempData["Hata"] = "Hizmet adı, geçerli süre (en az 5 dk) ve sıfır veya pozitif ücret zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _context.Klinikler.AnyAsync(k => k.Id == klinikId))
        {
            TempData["Hata"] = "Seçilen klinik bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var hizmet = new Hizmet
        {
            KlinikId = klinikId,
            Ad = ad.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim(),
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

        if (!await _context.Klinikler.AnyAsync(k => k.Id == klinikId))
        {
            TempData["Hata"] = "Seçilen klinik bulunamadı.";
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

        if (!await _context.Veterinerler.AnyAsync(v => v.Id == veterinerId))
        {
            TempData["Hata"] = "Seçilen veteriner bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        bool cakismaVar = await _context.VeterinerMusaitlikler.AnyAsync(m =>
            m.VeterinerId == veterinerId &&
            m.Gun == gun &&
            baslangicSaati < m.BitisSaati &&
            bitisSaati > m.BaslangicSaati);

        if (cakismaVar)
        {
            TempData["Hata"] = "Seçilen gün ve saat aralığı hekimin mevcut müsaitlik saatiyle çakışıyor.";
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

    [HttpGet]
    public async Task<IActionResult> RaporCsvIndir(DateTime? baslangic = null, DateTime? bitis = null)
    {
        var rapor = await _klinikServisi.HizmetCiroRaporuGetirAsync(baslangic, bitis?.Date.AddDays(1).AddTicks(-1));
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Hizmet,Klinik,AktifRandevu,OnayliTamamlanan,ToplamCiro");
        foreach (var item in rapor)
        {
            string hAdi = item.HizmetAdi.Replace("\"", "\"\"");
            string kAdi = item.KlinikAdi.Replace("\"", "\"\"");
            sb.AppendLine($"\"{hAdi}\",\"{kAdi}\",{item.ToplamRandevuSayisi},{item.OnayliVeyaTamamlananSayisi},{item.ToplamCiro:0.00}");
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"patidost-rapor-{DateTime.Today:yyyyMMdd}.csv");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetSil(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            TempData["Hata"] = "Hizmet kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        bool randevudaVar = await _context.Randevular.AnyAsync(r => r.HizmetId == id);
        if (randevudaVar)
        {
            TempData["Hata"] = "Randevu kayıtlarında kullanılan bir hizmet silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var iliskiler = _context.VeterinerHizmetler.Where(vh => vh.HizmetId == id);
        _context.VeterinerHizmetler.RemoveRange(iliskiler);
        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = $"{hizmet.Ad} hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var musaitlik = await _context.VeterinerMusaitlikler.FindAsync(id);
        if (musaitlik == null)
        {
            TempData["Hata"] = "Müsaitlik kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        _context.VeterinerMusaitlikler.Remove(musaitlik);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = "Müsaitlik saati silindi.";
        return RedirectToAction(nameof(Index));
    }
}
