using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Services.Implementations;

public class KlinikServisi : IKlinikServisi
{
    private readonly ApplicationDbContext _context;

    public KlinikServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinerUygunlukDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
    {
        if (tarih.Date < DateTime.Today)
            return new List<VeterinerUygunlukDto>();

        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null)
            return new List<VeterinerUygunlukDto>();

        var gun = tarih.DayOfWeek;
        var gunBaslangic = tarih.Date;
        var gunBitis = gunBaslangic.AddDays(1);

        var veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            .ToListAsync();

        var gunRandevulari = await _context.Randevular
            .Where(r => r.BaslangicZamani >= gunBaslangic
                     && r.BaslangicZamani < gunBitis
                     && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        var sonuc = new List<VeterinerUygunlukDto>();
        int adimDakika = 30;

        foreach (var vet in veterinerler)
        {
            var musaitlikler = vet.Musaitlikler.Where(m => m.Gun == gun).ToList();
            var bosSaatler = new List<string>();

            foreach (var m in musaitlikler)
            {
                var adayBaslangic = gunBaslangic.Add(m.BaslangicSaati);
                var mesaiBitis = gunBaslangic.Add(m.BitisSaati);

                while (adayBaslangic.AddMinutes(hizmet.SureDakika) <= mesaiBitis)
                {
                    var adayBitis = adayBaslangic.AddMinutes(hizmet.SureDakika);

                    bool cakismaVar = gunRandevulari.Any(r =>
                        r.VeterinerId == vet.Id &&
                        adayBaslangic < r.BitisZamani &&
                        adayBitis > r.BaslangicZamani);

                    if (!cakismaVar && adayBaslangic >= DateTime.Now.AddMinutes(-5))
                    {
                        bosSaatler.Add(adayBaslangic.ToString("HH:mm"));
                    }

                    adayBaslangic = adayBaslangic.AddMinutes(adimDakika);
                }
            }

            sonuc.Add(new VeterinerUygunlukDto
            {
                VeterinerId = vet.Id,
                VeterinerAdSoyad = vet.AdSoyad,
                UzmanlikAlani = vet.UzmanlikAlani,
                KlinikAd = vet.Klinik?.Ad ?? "",
                HizmetId = hizmet.Id,
                HizmetAd = hizmet.Ad,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                BosSaatler = bosSaatler
            });
        }

        return sonuc;
    }

    public async Task<IslemSonucuDto<AsiTakvimiDto>> AsiTakviminiGetirAsync(string hayvanAdi, string userId, bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return IslemSonucuDto<AsiTakvimiDto>.Hata("Evcil hayvan adı boş olamaz.");

        var sorgu = _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .Where(e => e.Ad.ToLower() == hayvanAdi.Trim().ToLower());

        if (!isAdminOrVet)
        {
            sorgu = sorgu.Where(e => e.SahipId == userId);
        }

        var hayvan = await sorgu.FirstOrDefaultAsync();
        if (hayvan == null)
            return IslemSonucuDto<AsiTakvimiDto>.Hata($"'{hayvanAdi}' adına erişilebilir bir evcil hayvan kaydı bulunamadı.");

        var bugun = DateTime.Today;
        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKaydiOzetDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar,
                Durum = "Tamamlandı"
            }).ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiKaydiOzetDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar,
                Durum = a.SonrakiDozTarihi!.Value.Date < bugun ? "Gecikmiş" :
                        a.SonrakiDozTarihi!.Value.Date <= bugun.AddDays(30) ? "Yaklaşıyor" : "Planlandı"
            }).ToList();

        return IslemSonucuDto<AsiTakvimiDto>.Ok(new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            Tur = hayvan.Tur,
            GecmisAsilar = gecmis,
            YaklasanAsilar = yaklasan
        });
    }

    public async Task<IslemSonucuDto<Randevu>> RandevuOlusturAsync(RandevuOlusturDto dto, string userId, bool isAdminOrVet)
    {
        if (dto.BaslangicZamani < DateTime.Now.AddMinutes(-1))
            return IslemSonucuDto<Randevu>.Hata("Geçmiş bir tarih veya saate randevu oluşturulamaz.");

        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == dto.EvcilHayvanId);
        if (hayvan == null)
            return IslemSonucuDto<Randevu>.Hata("Seçilen evcil hayvan bulunamadı.");

        if (!isAdminOrVet && hayvan.SahipId != userId)
            return IslemSonucuDto<Randevu>.Hata("Bu evcil hayvan size ait değil; randevu oluşturamazsınız.");

        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == dto.HizmetId);
        if (hizmet == null)
            return IslemSonucuDto<Randevu>.Hata("Seçilen hizmet bulunamadı.");

        var veteriner = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinerId);

        if (veteriner == null)
            return IslemSonucuDto<Randevu>.Hata("Seçilen veteriner hekim bulunamadı.");

        if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == dto.HizmetId))
            return IslemSonucuDto<Randevu>.Hata($"{veteriner.AdSoyad} bu hizmeti sunmamaktadır.");

        var bitisZamani = dto.BaslangicZamani.AddMinutes(hizmet.SureDakika);
        var gun = dto.BaslangicZamani.DayOfWeek;
        var basSaat = dto.BaslangicZamani.TimeOfDay;
        var bitSaat = bitisZamani.TimeOfDay;

        bool mesaiIcindeMi = veteriner.Musaitlikler.Any(m =>
            m.Gun == gun &&
            basSaat >= m.BaslangicSaati &&
            bitSaat <= m.BitisSaati);

        if (!mesaiIcindeMi)
            return IslemSonucuDto<Randevu>.Hata($"{veteriner.AdSoyad} seçilen gün ve saat aralığında ({basSaat:hh\\:mm} - {bitSaat:hh\\:mm}) müsait değil.");

        bool cakismaVar = await _context.Randevular.AnyAsync(r =>
            r.VeterinerId == dto.VeterinerId &&
            r.Durum != RandevuDurumu.Reddedildi &&
            dto.BaslangicZamani < r.BitisZamani &&
            bitisZamani > r.BaslangicZamani);

        if (cakismaVar)
            return IslemSonucuDto<Randevu>.Hata($"Seçilen saat aralığı ({dto.BaslangicZamani:HH:mm} - {bitisZamani:HH:mm}, {hizmet.SureDakika} dk) mevcut bir randevu ile çakışmaktadır.");

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            VeterinerId = veteriner.Id,
            HizmetId = hizmet.Id,
            BaslangicZamani = dto.BaslangicZamani,
            BitisZamani = bitisZamani,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return IslemSonucuDto<Randevu>.Ok(randevu, "Randevu 'Bekliyor' durumunda oluşturuldu.");
    }

    public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync(DateTime? baslangic = null, DateTime? bitis = null)
    {
        var hizmetler = await _context.Hizmetler
            .Include(h => h.Klinik)
            .ToListAsync();

        var randevuSorgusu = _context.Randevular.AsQueryable();

        if (baslangic.HasValue)
            randevuSorgusu = randevuSorgusu.Where(r => r.BaslangicZamani >= baslangic.Value);

        if (bitis.HasValue)
            randevuSorgusu = randevuSorgusu.Where(r => r.BaslangicZamani <= bitis.Value);

        var randevular = await randevuSorgusu.ToListAsync();

        var rapor = hizmetler
            .Select(h => new HizmetCiroRaporDto
            {
                HizmetId = h.Id,
                HizmetAdi = h.Ad,
                KlinikAdi = h.Klinik != null ? h.Klinik.Ad : string.Empty,
                ToplamRandevuSayisi = randevular.Count(r => r.HizmetId == h.Id && r.Durum != RandevuDurumu.Reddedildi),
                OnayliVeyaTamamlananSayisi = randevular.Count(r => r.HizmetId == h.Id &&
                    (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)),
                ToplamCiro = randevular
                    .Where(r => r.HizmetId == h.Id &&
                                (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi))
                    .Sum(r => r.Ucret)
            })
            .ToList();

        return rapor;
    }
}
