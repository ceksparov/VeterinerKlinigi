using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Evcil hayvan CRUD.
// Kim neyi görür: ErisimUzantilari.KullaniciyaGore (üye kendi hayvanlarını, hekim hastalarını, admin hepsini).
// Kim neyi değiştirir: yalnızca hayvanın sahibi ve admin (Duzenlenebilir metodu).
[Authorize]
public class EvcilHayvanController : Controller
{
    private readonly ApplicationDbContext _db;

    public EvcilHayvanController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /EvcilHayvan
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _db.EvcilHayvanlar
            .KullaniciyaGore(User)
            .Include(h => h.Sahip)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    // GET /EvcilHayvan/Detay/5 — hayvan bilgisi, aşı kayıtları ve randevuları.
    public async Task<IActionResult> Detay(int id)
    {
        // Başkasının hayvanının id'si yazılırsa filtre yüzünden null gelir → 404.
        var hayvan = await _db.EvcilHayvanlar
            .KullaniciyaGore(User)
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        ViewData["Duzenlenebilir"] = await Duzenlenebilir().AnyAsync(h => h.Id == id);
        return View(hayvan);
    }

    // GET /EvcilHayvan/Ekle — hayvanı yalnızca üyeler (hayvan sahipleri) ekler.
    [Authorize(Roles = SeedData.RolUye)]
    public IActionResult Ekle()
    {
        return View(new EvcilHayvanFormVM());
    }

    // POST /EvcilHayvan/Ekle
    [HttpPost]
    [Authorize(Roles = SeedData.RolUye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormVM vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var hayvan = new EvcilHayvan
        {
            Ad = vm.Ad,
            Tur = vm.Tur,
            Irk = vm.Irk,
            DogumTarihi = vm.DogumTarihi!.Value,
            Kilo = vm.Kilo!.Value,
            SahipId = User.KullaniciId()! // sahibi her zaman giriş yapan kullanıcı
        };
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    // GET /EvcilHayvan/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await Duzenlenebilir().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        ViewData["Id"] = id;
        return View(new EvcilHayvanFormVM
        {
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo
        });
    }

    // POST /EvcilHayvan/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormVM vm)
    {
        var hayvan = await Duzenlenebilir().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["Id"] = id;
            return View(vm);
        }

        hayvan.Ad = vm.Ad;
        hayvan.Tur = vm.Tur;
        hayvan.Irk = vm.Irk;
        hayvan.DogumTarihi = vm.DogumTarihi!.Value;
        hayvan.Kilo = vm.Kilo!.Value;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // GET /EvcilHayvan/Sil/5 — onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await Duzenlenebilir().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        return View(hayvan);
    }

    // POST /EvcilHayvan/SilOnay/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await Duzenlenebilir().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        // Randevu geçmişi olan hayvan silinmez (randevular ve ciro raporu bozulmasın).
        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = $"{hayvan.Ad} adına randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        // Aşı kayıtları ilişki gereği (Cascade) hayvanla birlikte silinir.
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Kullanıcının bilgilerini değiştirebileceği hayvanlar: admin hepsini, diğerleri kendi hayvanlarını.
    // Hekim hastasının bilgisini görür ama değiştiremez.
    private IQueryable<EvcilHayvan> Duzenlenebilir()
    {
        if (User.IsInRole(SeedData.RolAdmin))
            return _db.EvcilHayvanlar;

        var kullaniciId = User.KullaniciId();
        return _db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
    }
}
