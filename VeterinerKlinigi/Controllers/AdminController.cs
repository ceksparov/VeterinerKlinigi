using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Admin paneli: özet sayılar, onay bekleyen randevular, hizmet raporu ve klinik bilgileri.
// Sınıfın üstündeki [Authorize] bütün action'lara uygulanır: Admin olmayan giremez.
[Authorize(Roles = SeedData.RolAdmin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RaporServisi _raporServisi;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminController(ApplicationDbContext db, RaporServisi raporServisi, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _raporServisi = raporServisi;
        _userManager = userManager;
    }

    // GET /Admin
    public async Task<IActionResult> Index()
    {
        var vm = new AdminPanelVM
        {
            HizmetSayisi = await _db.Hizmetler.CountAsync(),
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            UyeSayisi = (await _userManager.GetUsersInRoleAsync(SeedData.RolUye)).Count,
            EvcilHayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),

            BekleyenRandevular = await _db.Randevular
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .OrderBy(r => r.Baslangic)
                .ToListAsync(),

            HizmetRaporu = await _raporServisi.HizmetRaporuAsync(),
            Klinik = await _db.KlinikBilgileri.FirstOrDefaultAsync()
        };
        return View(vm);
    }

    // GET /Admin/Klinik — klinik adı, adresi ve çalışma saatleri
    public async Task<IActionResult> Klinik()
    {
        var klinik = await _db.KlinikBilgileri.FirstAsync();
        return View(new KlinikFormVM
        {
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati
        });
    }

    // POST /Admin/Klinik
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Klinik(KlinikFormVM vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var klinik = await _db.KlinikBilgileri.FirstAsync();
        klinik.Ad = vm.Ad;
        klinik.Adres = vm.Adres;
        klinik.Telefon = vm.Telefon;
        klinik.AcilisSaati = vm.AcilisSaati!.Value;
        klinik.KapanisSaati = vm.KapanisSaati!.Value;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
