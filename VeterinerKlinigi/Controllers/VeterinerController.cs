using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Hekim CRUD. Listeyi ve detayı herkes görür; ekleme, düzenleme, silme yalnızca Admin.
[Authorize(Roles = SeedData.RolAdmin)]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // GET /Veteriner
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .OrderBy(v => v.Ad)
            .ToListAsync();
        return View(veterinerler);
    }

    // GET /Veteriner/Detay/5 — hekim, verdiği hizmetler ve haftalık çalışma saatleri.
    [AllowAnonymous]
    public async Task<IActionResult> Detay(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        return View(veteriner);
    }

    // GET /Veteriner/Ekle
    public async Task<IActionResult> Ekle()
    {
        await HizmetListesiniHazirlaAsync();
        return View(new VeterinerFormVM());
    }

    // POST /Veteriner/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormVM vm)
    {
        // Şifre yazıldıysa giriş hesabı açılacak; bunun için e-posta da gerekli.
        if (!string.IsNullOrEmpty(vm.Sifre) && string.IsNullOrEmpty(vm.Email))
            ModelState.AddModelError(nameof(vm.Email), "Giriş hesabı açmak için e-posta gereklidir.");

        if (!ModelState.IsValid)
        {
            await HizmetListesiniHazirlaAsync();
            return View(vm);
        }

        var veteriner = new Veteriner
        {
            Ad = vm.Ad,
            Soyad = vm.Soyad,
            UzmanlikAlani = vm.UzmanlikAlani,
            Telefon = vm.Telefon,
            Email = vm.Email,
            // İşaretlenen hizmetleri veritabanından çekip ilişkiye ekliyoruz (ara tabloya satır yazılır).
            Hizmetler = await _db.Hizmetler.Where(h => vm.HizmetIdleri.Contains(h.Id)).ToListAsync()
        };

        // Şifre girildiyse hekime "Veteriner" rolünde bir hesap açılır.
        if (!string.IsNullOrEmpty(vm.Sifre))
        {
            var hesap = new IdentityUser { UserName = vm.Email, Email = vm.Email, EmailConfirmed = true };
            var sonuc = await _userManager.CreateAsync(hesap, vm.Sifre);
            if (!sonuc.Succeeded)
            {
                ModelState.AddModelError(nameof(vm.Email), "Bu e-posta ile hesap açılamadı (zaten kayıtlı olabilir).");
                await HizmetListesiniHazirlaAsync();
                return View(vm);
            }
            await _userManager.AddToRoleAsync(hesap, SeedData.RolVeteriner);
            veteriner.KullaniciId = hesap.Id;
        }

        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{veteriner.TamAd} eklendi. Şimdi çalışma saatlerini ekleyebilirsiniz.";
        return RedirectToAction(nameof(Detay), new { id = veteriner.Id });
    }

    // GET /Veteriner/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        await HizmetListesiniHazirlaAsync();
        ViewData["Id"] = id;
        return View(new VeterinerFormVM
        {
            Ad = veteriner.Ad,
            Soyad = veteriner.Soyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            Telefon = veteriner.Telefon,
            Email = veteriner.Email,
            HizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        });
    }

    // POST /Veteriner/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormVM vm)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            await HizmetListesiniHazirlaAsync();
            ViewData["Id"] = id;
            return View(vm);
        }

        veteriner.Ad = vm.Ad;
        veteriner.Soyad = vm.Soyad;
        veteriner.UzmanlikAlani = vm.UzmanlikAlani;
        veteriner.Telefon = vm.Telefon;
        veteriner.Email = vm.Email;

        // Hizmet listesini baştan kuruyoruz: EF Core ara tablodaki eksik satırları siler, yenileri ekler.
        veteriner.Hizmetler.Clear();
        veteriner.Hizmetler.AddRange(await _db.Hizmetler.Where(h => vm.HizmetIdleri.Contains(h.Id)).ToListAsync());

        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{veteriner.TamAd} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // GET /Veteriner/Sil/5 — onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner is null)
            return NotFound();

        return View(veteriner);
    }

    // POST /Veteriner/SilOnay/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner is null)
            return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"{veteriner.TamAd} adına randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        // Hekimin giriş hesabı da silinir. Müsaitlikler ilişki gereği (Cascade) kendiliğinden silinir.
        if (veteriner.KullaniciId is not null)
        {
            var hesap = await _userManager.FindByIdAsync(veteriner.KullaniciId);
            if (hesap is not null)
                await _userManager.DeleteAsync(hesap);
        }

        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{veteriner.TamAd} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki hizmet kutucukları için tüm hizmetler.
    private async Task HizmetListesiniHazirlaAsync()
    {
        ViewData["Hizmetler"] = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }
}
