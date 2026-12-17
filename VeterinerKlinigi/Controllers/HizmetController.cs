using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Hizmet CRUD. Listeyi ve detayı herkes görür; ekleme, düzenleme, silme yalnızca Admin.
[Authorize(Roles = SeedData.RolAdmin)]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _db;

    public HizmetController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Hizmet
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    // GET /Hizmet/Detay/5 — hizmeti ve onu veren hekimleri gösterir.
    [AllowAnonymous]
    public async Task<IActionResult> Detay(int id)
    {
        var hizmet = await _db.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
            return NotFound();

        return View(hizmet);
    }

    // GET /Hizmet/Ekle
    public IActionResult Ekle()
    {
        return View(new HizmetFormVM());
    }

    // POST /Hizmet/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetFormVM vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var hizmet = new Hizmet
        {
            Ad = vm.Ad,
            Aciklama = vm.Aciklama,
            SureDakika = vm.SureDakika!.Value,
            Ucret = vm.Ucret!.Value
        };
        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();

        // PRG: kayıttan sonra yönlendir; sayfa yenilenirse form tekrar gönderilmez.
        TempData["Mesaj"] = $"'{hizmet.Ad}' eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Hizmet/Duzenle/5 — formu mevcut değerlerle doldurur.
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        ViewData["Id"] = id;
        return View(new HizmetFormVM
        {
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret
        });
    }

    // POST /Hizmet/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetFormVM vm)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["Id"] = id;
            return View(vm);
        }

        // Var olan nesnenin alanlarını değiştiriyoruz; EF Core değişeni takip edip UPDATE yazar.
        hizmet.Ad = vm.Ad;
        hizmet.Aciklama = vm.Aciklama;
        hizmet.SureDakika = vm.SureDakika!.Value;
        hizmet.Ucret = vm.Ucret!.Value;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"'{hizmet.Ad}' güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Hizmet/Sil/5 — onay sayfası. Silme işlemi GET ile yapılmaz.
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        return View(hizmet);
    }

    // POST /Hizmet/SilOnay/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        // Randevusu olan hizmet silinmez; geçmiş randevular ve ciro raporu bozulmasın.
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"'{hizmet.Ad}' hizmetine ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"'{hizmet.Ad}' silindi.";
        return RedirectToAction(nameof(Index));
    }
}
