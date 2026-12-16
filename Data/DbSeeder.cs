using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        string[] roller = ["Admin", "Veteriner", "Uye"];
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // 1. Zorunlu Admin Hesabı
        const string adminEmail = "b231200015@sakarya.edu.tr";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                AdSoyad = "Hidayet Opuz (Admin)"
            };
            await userManager.CreateAsync(adminUser, "sau");
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        // 2. Örnek Veteriner Kullanıcıları
        const string vetEmail = "vet1@sakarya.edu.tr";
        var vetUser = await userManager.FindByEmailAsync(vetEmail);
        if (vetUser == null)
        {
            vetUser = new ApplicationUser
            {
                UserName = vetEmail,
                Email = vetEmail,
                EmailConfirmed = true,
                AdSoyad = "Dr. Elif Demir"
            };
            await userManager.CreateAsync(vetUser, "Sau123!");
            await userManager.AddToRoleAsync(vetUser, "Veteriner");
        }

        const string vet2Email = "vet2@sakarya.edu.tr";
        var vet2User = await userManager.FindByEmailAsync(vet2Email);
        if (vet2User == null)
        {
            vet2User = new ApplicationUser
            {
                UserName = vet2Email,
                Email = vet2Email,
                EmailConfirmed = true,
                AdSoyad = "Dr. Mert Kaya"
            };
            await userManager.CreateAsync(vet2User, "Sau123!");
            await userManager.AddToRoleAsync(vet2User, "Veteriner");
        }

        // 3. Örnek Üyeler (Hayvan Sahipleri)
        const string uyeEmail = "uye1@sakarya.edu.tr";
        var uyeUser = await userManager.FindByEmailAsync(uyeEmail);
        if (uyeUser == null)
        {
            uyeUser = new ApplicationUser
            {
                UserName = uyeEmail,
                Email = uyeEmail,
                EmailConfirmed = true,
                AdSoyad = "Ahmet Yılmaz"
            };
            await userManager.CreateAsync(uyeUser, "Sau123!");
            await userManager.AddToRoleAsync(uyeUser, "Uye");
        }

        const string uye2Email = "uye2@sakarya.edu.tr";
        var uye2User = await userManager.FindByEmailAsync(uye2Email);
        if (uye2User == null)
        {
            uye2User = new ApplicationUser
            {
                UserName = uye2Email,
                Email = uye2Email,
                EmailConfirmed = true,
                AdSoyad = "Selin Karahan"
            };
            await userManager.CreateAsync(uye2User, "Sau123!");
            await userManager.AddToRoleAsync(uye2User, "Uye");
        }

        // 4. Klinik, Hizmetler ve Veterinerler
        var klinik = await context.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
        {
            klinik = new Klinik
            {
                Ad = "PatiDost Veteriner Kliniği",
                Adres = "Serdivan / Sakarya",
                CalismaSaatleri = "09:00 - 18:00"
            };
            context.Klinikler.Add(klinik);
            await context.SaveChangesAsync();
        }

        var hizmetler = await context.Hizmetler.Where(h => h.KlinikId == klinik.Id).ToListAsync();
        if (hizmetler.Count == 0)
        {
            var muayene = new Hizmet { KlinikId = klinik.Id, Ad = "Genel Muayene", Aciklama = "Detaylı sağlık kontrolü", SureDakika = 30, Ucret = 750 };
            var asi = new Hizmet { KlinikId = klinik.Id, Ad = "Aşı Uygulaması", Aciklama = "Koruyucu aşı ve takip", SureDakika = 20, Ucret = 600 };
            var tras = new Hizmet { KlinikId = klinik.Id, Ad = "Tıraş ve Bakım", Aciklama = "Tüy kesimi ve tırnak bakımı", SureDakika = 45, Ucret = 900 };
            hizmetler = [muayene, asi, tras];
            context.Hizmetler.AddRange(hizmetler);
            await context.SaveChangesAsync();
        }

        var vet1 = await context.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad == "Dr. Elif Demir");
        if (vet1 == null)
        {
            vet1 = new Veteriner
            {
                KlinikId = klinik.Id,
                UserId = vetUser.Id,
                AdSoyad = "Dr. Elif Demir",
                UzmanlikAlani = "Küçük Hayvan & Dahiliye"
            };
            context.Veterinerler.Add(vet1);
            await context.SaveChangesAsync();
        }

        var vet2 = await context.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad == "Dr. Mert Kaya");
        if (vet2 == null)
        {
            vet2 = new Veteriner
            {
                KlinikId = klinik.Id,
                UserId = vet2User.Id,
                AdSoyad = "Dr. Mert Kaya",
                UzmanlikAlani = "Cerrahi, Diş Sağlığı & Bakım"
            };
            context.Veterinerler.Add(vet2);
            await context.SaveChangesAsync();
        }

        var vet3 = await context.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad == "Dr. Zeynep Arslan");
        if (vet3 == null)
        {
            vet3 = new Veteriner
            {
                KlinikId = klinik.Id,
                AdSoyad = "Dr. Zeynep Arslan",
                UzmanlikAlani = "Aşı, Koruyucu Hekimlik & Dermatoloji"
            };
            context.Veterinerler.Add(vet3);
            await context.SaveChangesAsync();
        }

        var tumVetler = new[] { vet1, vet2, vet3 };
        foreach (var v in tumVetler)
        {
            foreach (var h in hizmetler)
            {
                bool bagli = await context.VeterinerHizmetler.AnyAsync(vh => vh.VeterinerId == v.Id && vh.HizmetId == h.Id);
                if (!bagli)
                {
                    context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = v.Id, HizmetId = h.Id });
                }
            }

            bool musaitlikVar = await context.VeterinerMusaitlikler.AnyAsync(m => m.VeterinerId == v.Id);
            if (!musaitlikVar)
            {
                foreach (DayOfWeek gun in Enum.GetValues<DayOfWeek>())
                {
                    if (gun != DayOfWeek.Sunday)
                    {
                        context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                        {
                            VeterinerId = v.Id,
                            Gun = gun,
                            BaslangicSaati = new TimeSpan(9, 0, 0),
                            BitisSaati = new TimeSpan(18, 0, 0)
                        });
                    }
                }
            }
        }
        await context.SaveChangesAsync();

        // 5. Örnek Evcil Hayvanlar (Toplam 5 Hasta) ve Aşı Kayıtları
        async Task<EvcilHayvan> HayvanGetirVeyaEkle(string ad, string sahipId, string tur, string irk, DateTime dogum, decimal kilo, string asiAdi, string asiNot)
        {
            var mevcut = await context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Ad == ad && e.SahipId == sahipId);
            if (mevcut != null) return mevcut;

            var yeni = new EvcilHayvan
            {
                SahipId = sahipId,
                Ad = ad,
                Tur = tur,
                Irk = irk,
                DogumTarihi = dogum,
                Kilo = kilo
            };
            context.EvcilHayvanlar.Add(yeni);
            await context.SaveChangesAsync();

            context.AsiKayitlari.Add(new AsiKaydi
            {
                EvcilHayvanId = yeni.Id,
                AsiAdi = asiAdi,
                YapildigiTarih = DateTime.Today.AddMonths(-4),
                SonrakiDozTarihi = DateTime.Today.AddDays(20),
                Notlar = asiNot
            });
            await context.SaveChangesAsync();
            return yeni;
        }

        var pamuk = await HayvanGetirVeyaEkle("Pamuk", uyeUser.Id, "Kedi", "British Shorthair", DateTime.Today.AddYears(-1).AddMonths(-3), 4.4m, "Karma Aşı", "İlk doz sorunsuz uygulandı.");
        var boncuk = await HayvanGetirVeyaEkle("Boncuk", uyeUser.Id, "Köpek", "Golden Retriever", DateTime.Today.AddYears(-2), 24.5m, "Kuduz & Lösemi", "Yıllık koruyucu aşı takvimi güncel.");
        var max = await HayvanGetirVeyaEkle("Max", uyeUser.Id, "Köpek", "French Bulldog", DateTime.Today.AddMonths(-10), 11.2m, "Parvo & Karma", "Gelişim kontrolü normal.");
        var limon = await HayvanGetirVeyaEkle("Limon", uye2User.Id, "Kedi", "Tekir", DateTime.Today.AddYears(-3), 4.1m, "Karma Aşı", "Deri ve tüy muayenesi yapıldı.");
        var zeytin = await HayvanGetirVeyaEkle("Zeytin", uye2User.Id, "Kuş", "Muhabbet Kuşu", DateTime.Today.AddMonths(-8), 0.05m, "Vitamin & Parazit Destek", "Kafes ve beslenme danışmanlığı verildi.");

        // 6. Örnek Randevular (Toplam 5 Randevu)
        var hMuayene = hizmetler.FirstOrDefault(h => h.Ad == "Genel Muayene") ?? hizmetler.First();
        var hAsi = hizmetler.FirstOrDefault(h => h.Ad == "Aşı Uygulaması") ?? hizmetler.First();
        var hTras = hizmetler.FirstOrDefault(h => h.Ad == "Tıraş ve Bakım") ?? hizmetler.First();

        async Task RandevuEkleEgerYoksa(EvcilHayvan hayvan, Veteriner vet, Hizmet hizmet, DateTime baslangic, RandevuDurumu durum, string? not)
        {
            bool varMi = await context.Randevular.AnyAsync(r =>
                r.EvcilHayvanId == hayvan.Id &&
                r.VeterinerId == vet.Id &&
                r.HizmetId == hizmet.Id);

            if (!varMi)
            {
                context.Randevular.Add(new Randevu
                {
                    EvcilHayvanId = hayvan.Id,
                    VeterinerId = vet.Id,
                    HizmetId = hizmet.Id,
                    BaslangicZamani = baslangic,
                    BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
                    Ucret = hizmet.Ucret,
                    Durum = durum,
                    MuayeneNotu = not
                });
            }
        }

        await RandevuEkleEgerYoksa(pamuk, vet1, hMuayene, DateTime.Today.AddDays(1).AddHours(10), RandevuDurumu.Onaylandi, "Genel kontrol ve iştah takibi.");
        await RandevuEkleEgerYoksa(boncuk, vet3, hAsi, DateTime.Today.AddDays(1).AddHours(11).AddMinutes(30), RandevuDurumu.Bekliyor, "Rapel aşı uygulaması planlandı.");
        await RandevuEkleEgerYoksa(max, vet2, hTras, DateTime.Today.AddDays(2).AddHours(14), RandevuDurumu.Bekliyor, "Mevsimsel tüy bakımı ve tırnak kesimi.");
        await RandevuEkleEgerYoksa(limon, vet1, hMuayene, DateTime.Today.AddDays(-2).AddHours(15), RandevuDurumu.Tamamlandi, "Muayene tamamlandı, genel sağlık durumu iyi.");
        await RandevuEkleEgerYoksa(zeytin, vet3, hAsi, DateTime.Today.AddDays(-1).AddHours(10).AddMinutes(30), RandevuDurumu.Tamamlandi, "Destek ve bakım önerileri verildi.");

        await context.SaveChangesAsync();
    }
}
