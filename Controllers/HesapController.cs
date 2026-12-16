using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Controllers;

public class GirisModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    public string Sifre { get; set; } = string.Empty;

    public bool BeniHatirla { get; set; }
}

public class KayitModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur."), StringLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur."), EmailAddress(ErrorMessage = "Geçerli e-posta giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur."), MinLength(3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur."), Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string SifreTekrar { get; set; } = string.Empty;
}

public class ProfilGuncelleModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur."), StringLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz."), StringLength(30)]
    public string? Telefon { get; set; }
}

public class SifreDegistirModel
{
    [Required(ErrorMessage = "Mevcut şifre zorunludur.")]
    [DataType(DataType.Password)]
    public string MevcutSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre zorunludur."), MinLength(3, ErrorMessage = "Yeni şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string YeniSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre tekrarı zorunludur."), Compare(nameof(YeniSifre), ErrorMessage = "Yeni şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string YeniSifreTekrar { get; set; } = string.Empty;
}

public class ProfilSayfaModel
{
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public ProfilGuncelleModel Profil { get; set; } = new();
    public SifreDegistirModel Sifre { get; set; } = new();
}

public class HesapController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public HesapController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    private async Task<ProfilSayfaModel> ProfilModeliHazirlaAsync(ApplicationUser user, ProfilGuncelleModel? profil = null, SifreDegistirModel? sifre = null)
    {
        var roller = await _userManager.GetRolesAsync(user);
        return new ProfilSayfaModel
        {
            Email = user.Email ?? user.UserName ?? string.Empty,
            Rol = roller.FirstOrDefault() ?? "Üye",
            Profil = profil ?? new ProfilGuncelleModel
            {
                AdSoyad = user.AdSoyad,
                Telefon = user.PhoneNumber
            },
            Sifre = sifre ?? new SifreDegistirModel()
        };
    }

    [HttpGet, Authorize]
    public async Task<IActionResult> Profil()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return RedirectToAction(nameof(Giris));

        return View(await ProfilModeliHazirlaAsync(user));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> ProfilGuncelle([Bind(Prefix = "Profil")] ProfilGuncelleModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return RedirectToAction(nameof(Giris));

        if (!ModelState.IsValid)
            return View(nameof(Profil), await ProfilModeliHazirlaAsync(user, profil: model));

        user.AdSoyad = model.AdSoyad.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var err in updateResult.Errors)
                ModelState.AddModelError(string.Empty, err.Description);
            return View(nameof(Profil), await ProfilModeliHazirlaAsync(user, profil: model));
        }

        TempData["Mesaj"] = "Profil bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir([Bind(Prefix = "Sifre")] SifreDegistirModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return RedirectToAction(nameof(Giris));

        if (!ModelState.IsValid)
            return View(nameof(Profil), await ProfilModeliHazirlaAsync(user, sifre: model));

        var changeResult = await _userManager.ChangePasswordAsync(user, model.MevcutSifre, model.YeniSifre);
        if (!changeResult.Succeeded)
        {
            foreach (var err in changeResult.Errors)
                ModelState.AddModelError(string.Empty, err.Description);
            return View(nameof(Profil), await ProfilModeliHazirlaAsync(user, sifre: model));
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Mesaj"] = "Şifreniz başarıyla değiştirildi.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new GirisModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _signInManager.PasswordSignInAsync(model.Email.Trim(), model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Kayit()
    {
        return View(new KayitModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            AdSoyad = model.AdSoyad.Trim(),
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, model.Sifre);
        if (!createResult.Succeeded)
        {
            foreach (var err in createResult.Errors)
                ModelState.AddModelError(string.Empty, err.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Uye");
        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Yetkisiz()
    {
        return View();
    }
}
