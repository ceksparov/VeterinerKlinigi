using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Giriş, üye olma, çıkış ve MCP anahtarı sayfaları.
// Identity'nin hazır (İngilizce) sayfaları yerine kendi Türkçe sayfalarımızı yazdık.
// UserManager: kullanıcı oluşturma, rol ekleme. SignInManager: giriş / çıkış (çerez).
public class HesapController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public HesapController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager, ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    // GET /Hesap/Giris
    public IActionResult Giris(string? returnUrl = null)
    {
        return View(new GirisVM { DonusAdresi = returnUrl });
    }

    // POST /Hesap/Giris
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        // Kullanıcı adı olarak e-posta kullanıyoruz (kayıtta UserName = Email).
        var sonuc = await _signInManager.PasswordSignInAsync(vm.Email, vm.Sifre, vm.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            // Hangi alanın yanlış olduğunu söylemiyoruz; bu, e-postaların tahmin edilmesini zorlaştırır.
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(vm);
        }

        // Sadece kendi sitemizdeki adreslere dönüyoruz (dışarıya yönlendirme saldırısını önler).
        if (Url.IsLocalUrl(vm.DonusAdresi))
            return Redirect(vm.DonusAdresi);

        return RedirectToAction("Index", "Home");
    }

    // GET /Hesap/Kayit
    public IActionResult Kayit()
    {
        return View(new KayitVM());
    }

    // POST /Hesap/Kayit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitVM vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var kullanici = new IdentityUser { UserName = vm.Email, Email = vm.Email };
        var sonuc = await _userManager.CreateAsync(kullanici, vm.Sifre);
        if (!sonuc.Succeeded)
        {
            // Örn. e-posta zaten kayıtlıysa Identity hata döner.
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError("", hata.Code == "DuplicateUserName" || hata.Code == "DuplicateEmail"
                    ? "Bu e-posta adresiyle zaten bir hesap var."
                    : hata.Description);
            return View(vm);
        }

        // Kayıt olan herkes hayvan sahibidir: "Uye" rolü.
        await _userManager.AddToRoleAsync(kullanici, SeedData.RolUye);
        await _signInManager.SignInAsync(kullanici, isPersistent: false);

        TempData["Mesaj"] = "Üyeliğiniz oluşturuldu. Şimdi evcil hayvanınızı ekleyebilirsiniz.";
        return RedirectToAction("Index", "EvcilHayvan");
    }

    // POST /Hesap/Cikis — çıkış formla (POST) yapılır, böylece başka bir site bir bağlantıyla
    // kullanıcıyı habersizce çıkış yaptıramaz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // Yetkisi olmayan bir sayfaya girilmeye çalışılınca buraya yönlendirilir.
    public IActionResult ErisimYok()
    {
        return View();
    }

    // GET /Hesap/McpAnahtari — anahtar oluşturma ve MCP istemcisi ayarları.
    [Authorize]
    public async Task<IActionResult> McpAnahtari()
    {
        var kullaniciId = User.KullaniciId();
        ViewData["AnahtarVar"] = await _db.McpAnahtarlari.AnyAsync(a => a.KullaniciId == kullaniciId);
        return View();
    }

    // POST /Hesap/McpAnahtariOlustur — yeni anahtar üretir, eskisi geçersiz olur.
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> McpAnahtariOlustur()
    {
        var kullaniciId = User.KullaniciId()!;

        // Tahmin edilemez, rastgele 32 bayt → "vk_..." ile başlayan metin.
        var anahtar = "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower();

        var eski = await _db.McpAnahtarlari.FirstOrDefaultAsync(a => a.KullaniciId == kullaniciId);
        if (eski is not null)
            _db.McpAnahtarlari.Remove(eski);

        // Veritabanına anahtarın kendisi değil, özeti yazılır.
        _db.McpAnahtarlari.Add(new McpAnahtari
        {
            KullaniciId = kullaniciId,
            AnahtarOzeti = McpAnahtarDogrulayici.Ozet(anahtar)
        });
        await _db.SaveChangesAsync();

        // Anahtar yalnızca bir kez, bir sonraki sayfada gösterilir.
        TempData["YeniAnahtar"] = anahtar;
        return RedirectToAction(nameof(McpAnahtari));
    }
}
