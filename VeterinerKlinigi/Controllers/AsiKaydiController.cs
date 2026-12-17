using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Aşı kaydı CRUD. Aşı kayıtları hayvanın detay sayfasında listelenir.
// Bir aşı kaydına erişim, ait olduğu hayvana erişimden gelir:
// hayvanı görebilen (sahibi, hekimi, admin) aşı kaydı ekleyip düzenleyebilir.
[Authorize]
public class AsiKaydiController : Controller
{
    private readonly ApplicationDbContext _db;

    public AsiKaydiController(ApplicationDbContext db)
    {
        _db = db;
    }

    // Listeleme ayrı bir sayfada değil, hayvanın detay sayfasında (EvcilHayvan/Detay) yapılır.

    // GET /AsiKaydi/Ekle?evcilHayvanId=3
    public async Task<IActionResult> Ekle(int evcilHayvanId)
    {
        var hayvan = await ErisilebilirHayvanAsync(evcilHayvanId);
        if (hayvan is null)
            return NotFound();

        ViewData["Hayvan"] = hayvan;
        return View(new AsiKaydiFormVM { EvcilHayvanId = evcilHayvanId, YapildigiTarih = DateTime.Today });
    }

    // POST /AsiKaydi/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydiFormVM vm)
    {
        // Formdaki gizli EvcilHayvanId değiştirilmiş olabilir; erişimi tekrar kontrol ediyoruz.
        var hayvan = await ErisilebilirHayvanAsync(vm.EvcilHayvanId);
        if (hayvan is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["Hayvan"] = hayvan;
            return View(vm);
        }

        _db.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = vm.AsiAdi,
            YapildigiTarih = vm.YapildigiTarih!.Value,
            SonrakiDozTarihi = vm.SonrakiDozTarihi
        });
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} için aşı kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvan.Id });
    }

    // GET /AsiKaydi/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await ErisilebilirKayitAsync(id);
        if (kayit is null)
            return NotFound();

        ViewData["Id"] = id;
        ViewData["Hayvan"] = kayit.EvcilHayvan;
        return View(new AsiKaydiFormVM
        {
            EvcilHayvanId = kayit.EvcilHayvanId,
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi
        });
    }

    // POST /AsiKaydi/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormVM vm)
    {
        var kayit = await ErisilebilirKayitAsync(id);
        if (kayit is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["Id"] = id;
            ViewData["Hayvan"] = kayit.EvcilHayvan;
            return View(vm);
        }

        // Kaydın hangi hayvana ait olduğu değiştirilmez; sadece aşı bilgileri güncellenir.
        kayit.AsiAdi = vm.AsiAdi;
        kayit.YapildigiTarih = vm.YapildigiTarih!.Value;
        kayit.SonrakiDozTarihi = vm.SonrakiDozTarihi;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    // GET /AsiKaydi/Sil/5 — onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await ErisilebilirKayitAsync(id);
        if (kayit is null)
            return NotFound();

        return View(kayit);
    }

    // POST /AsiKaydi/SilOnay/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var kayit = await ErisilebilirKayitAsync(id);
        if (kayit is null)
            return NotFound();

        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    private Task<EvcilHayvan?> ErisilebilirHayvanAsync(int hayvanId)
        => _db.EvcilHayvanlar.KullaniciyaGore(User).FirstOrDefaultAsync(h => h.Id == hayvanId);

    // Aşı kaydını, ancak kullanıcının erişebildiği bir hayvana aitse getirir.
    private Task<AsiKaydi?> ErisilebilirKayitAsync(int kayitId)
    {
        var hayvanlar = _db.EvcilHayvanlar.KullaniciyaGore(User);
        return _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => hayvanlar.Any(h => h.Id == a.EvcilHayvanId))
            .FirstOrDefaultAsync(a => a.Id == kayitId);
    }
}
