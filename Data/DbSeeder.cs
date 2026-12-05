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

        // 2. Örnek Veteriner Kullanıcısı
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

        // 3. Örnek Üye (Hayvan Sahibi)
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

        // 4. Klinik, Hizmetler ve Veteriner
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

            var muayene = new Hizmet { KlinikId = klinik.Id, Ad = "Genel Muayene", Aciklama = "Detaylı sağlık kontrolü", SureDakika = 30, Ucret = 750 };
            var asi = new Hizmet { KlinikId = klinik.Id, Ad = "Aşı Uygulaması", Aciklama = "Koruyucu aşı ve takip", SureDakika = 20, Ucret = 600 };
            var tras = new Hizmet { KlinikId = klinik.Id, Ad = "Tıraş ve Bakım", Aciklama = "Tüy kesimi ve tırnak bakımı", SureDakika = 45, Ucret = 900 };

            context.Hizmetler.AddRange(muayene, asi, tras);
            await context.SaveChangesAsync();

            var veteriner = new Veteriner
            {
                KlinikId = klinik.Id,
                UserId = vetUser.Id,
                AdSoyad = "Dr. Elif Demir",
                UzmanlikAlani = "Küçük Hayvan & Dahiliye"
            };
            context.Veterinerler.Add(veteriner);
            await context.SaveChangesAsync();

            context.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { VeterinerId = veteriner.Id, HizmetId = muayene.Id },
                new VeterinerHizmet { VeterinerId = veteriner.Id, HizmetId = asi.Id },
                new VeterinerHizmet { VeterinerId = veteriner.Id, HizmetId = tras.Id }
            );

            foreach (DayOfWeek gun in Enum.GetValues<DayOfWeek>())
            {
                if (gun != DayOfWeek.Sunday)
                {
                    context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                    {
                        VeterinerId = veteriner.Id,
                        Gun = gun,
                        BaslangicSaati = new TimeSpan(9, 0, 0),
                        BitisSaati = new TimeSpan(17, 0, 0)
                    });
                }
            }

            await context.SaveChangesAsync();
        }

        // 5. Örnek Evcil Hayvan (Pamuk) ve Aşı Kaydı
        var pamuk = await context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Ad == "Pamuk" && e.SahipId == uyeUser.Id);
        if (pamuk == null)
        {
            pamuk = new EvcilHayvan
            {
                SahipId = uyeUser.Id,
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "British Shorthair",
                DogumTarihi = DateTime.Today.AddYears(-1).AddMonths(-3),
                Kilo = 4.4m
            };
            context.EvcilHayvanlar.Add(pamuk);
            await context.SaveChangesAsync();

            context.AsiKayitlari.Add(new AsiKaydi
            {
                EvcilHayvanId = pamuk.Id,
                AsiAdi = "Karma Aşı",
                YapildigiTarih = DateTime.Today.AddMonths(-6),
                SonrakiDozTarihi = DateTime.Today.AddDays(15),
                Notlar = "İlk doz sorunsuz uygulandı."
            });
            await context.SaveChangesAsync();
        }
    }
}
