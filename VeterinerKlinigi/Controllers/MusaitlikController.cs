using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Hekimin haftalık çalışma aralıklarını ekleme / silme (yalnızca Admin).
// Aralıklar hekimin detay sayfasında listelenir.
[Authorize(Roles = SeedData.RolAdmin)]
public class MusaitlikController : Controller
{
    private readonly ApplicationDbContext _db;

    public MusaitlikController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Musaitlik/Ekle?veterinerId=1
    public async Task<IActionResult> Ekle(int veterinerId)
    {
        var veteriner = await _db.Veterinerler.FindAsync(veterinerId);
        if (veteriner is null)
            return NotFound();

        await FormBilgileriniHazirlaAsync(veteriner);
        return View(new MusaitlikFormVM { VeterinerId = veterinerId });
    }

    // POST /Musaitlik/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(MusaitlikFormVM vm)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == vm.VeterinerId);
        if (veteriner is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var bas = vm.BaslangicSaati!.Value;
            var bit = vm.BitisSaati!.Value;

            // Kural: çalışma aralığı kliniğin açık olduğu saatlerin içinde olmalı.
            var klinik = await _db.KlinikBilgileri.FirstAsync();
            if (bas < klinik.AcilisSaati || bit > klinik.KapanisSaati)
                ModelState.AddModelError("", $"Klinik {klinik.AcilisSaati:HH\\:mm} - {klinik.KapanisSaati:HH\\:mm} arasında açık. Aralık bu saatlerin içinde olmalı.");

            // Kural: aynı gün içindeki başka bir aralıkla üst üste binmemeli.
            if (veteriner.Musaitlikler.Any(m => m.Gun == vm.Gun && m.BaslangicSaati < bit && m.BitisSaati > bas))
                ModelState.AddModelError("", "Bu aralık hekimin aynı gündeki başka bir çalışma aralığıyla çakışıyor.");
        }

        if (!ModelState.IsValid)
        {
            await FormBilgileriniHazirlaAsync(veteriner);
            return View(vm);
        }

        _db.Musaitlikler.Add(new Musaitlik
        {
            VeterinerId = vm.VeterinerId,
            Gun = vm.Gun!.Value,
            BaslangicSaati = vm.BaslangicSaati!.Value,
            BitisSaati = vm.BitisSaati!.Value
        });
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Çalışma aralığı eklendi.";
        return RedirectToAction("Detay", "Veteriner", new { id = vm.VeterinerId });
    }

    // POST /Musaitlik/Sil/5 — küçük bir kayıt olduğu için ayrı onay sayfası yerine
    // detay sayfasındaki butonda tarayıcının onay penceresi kullanılır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var musaitlik = await _db.Musaitlikler.FindAsync(id);
        if (musaitlik is null)
            return NotFound();

        _db.Musaitlikler.Remove(musaitlik);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Çalışma aralığı silindi.";
        return RedirectToAction("Detay", "Veteriner", new { id = musaitlik.VeterinerId });
    }

    private async Task FormBilgileriniHazirlaAsync(Veteriner veteriner)
    {
        ViewData["Veteriner"] = veteriner;
        ViewData["Klinik"] = await _db.KlinikBilgileri.FirstAsync();
    }
}
