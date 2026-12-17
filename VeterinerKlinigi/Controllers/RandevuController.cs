using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Randevu sayfaları.
// - Üye: randevu alır, bekleyen randevusunu düzenler veya iptal eder.
// - Hekim: kendi randevularını onaylar / reddeder, muayene notu girer.
// - Admin: hepsini görür ve yönetir.
// Çakışma ve müsaitlik kuralları burada değil, RandevuServisi'nde.
[Authorize]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RandevuServisi _randevuServisi;

    public RandevuController(ApplicationDbContext db, RandevuServisi randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    // GET /Randevu?durum=Bekliyor — kullanıcının görebildiği randevular, isteğe bağlı durum filtresiyle.
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var sorgu = _db.Randevular
            .KullaniciyaGore(User)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        ViewData["Durum"] = durum;
        var randevular = await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();
        return View(randevular);
    }

    // GET /Randevu/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _db.Randevular
            .KullaniciyaGore(User)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        return View(randevu);
    }

    // GET /Randevu/Ekle — randevuyu yalnızca üyeler (hayvan sahipleri) alır.
    [Authorize(Roles = SeedData.RolUye)]
    public async Task<IActionResult> Ekle(int? evcilHayvanId)
    {
        var vm = new RandevuFormVM { EvcilHayvanId = evcilHayvanId };
        await FormListeleriniHazirlaAsync();
        return View(vm);
    }

    // POST /Randevu/Ekle
    [HttpPost]
    [Authorize(Roles = SeedData.RolUye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(RandevuFormVM vm)
    {
        if (ModelState.IsValid)
        {
            // Tarih ve saat ayrı kutulardan geliyor; birleştirip tek bir DateTime yapıyoruz.
            var baslangic = vm.Tarih!.Value.ToDateTime(vm.Saat!.Value);

            var (randevu, hata) = await _randevuServisi.OlusturAsync(
                User, vm.EvcilHayvanId!.Value, vm.HizmetId!.Value, vm.VeterinerId!.Value, baslangic);

            if (hata is null)
            {
                TempData["Mesaj"] = "Randevunuz alındı. Klinik onayladığında durumu 'Onaylandı' olacak.";
                return RedirectToAction(nameof(Detay), new { id = randevu!.Id });
            }

            // Saat uygun değilse kullanıcıyı uyarıyoruz: neden, formun üstünde görünür.
            ModelState.AddModelError("", hata);
        }

        await FormListeleriniHazirlaAsync();
        return View(vm);
    }

    // GET /Randevu/Duzenle/5 — bekleyen randevunun hekimini, tarihini veya saatini değiştirir.
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await SahibininRandevulari()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca onay bekleyen randevular değiştirilebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        await FormListeleriniHazirlaAsync();
        ViewData["Randevu"] = randevu;
        return View(new RandevuFormVM
        {
            EvcilHayvanId = randevu.EvcilHayvanId,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.Baslangic),
            Saat = TimeOnly.FromDateTime(randevu.Baslangic)
        });
    }

    // POST /Randevu/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuFormVM vm)
    {
        var randevu = await SahibininRandevulari()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            // Hayvan ve hizmet değiştirilemez (formdaki değerler kullanılmaz); sadece hekim ve zaman.
            var hata = await _randevuServisi.GuncelleAsync(randevu, vm.VeterinerId!.Value, vm.Tarih!.Value.ToDateTime(vm.Saat!.Value));
            if (hata is null)
            {
                TempData["Mesaj"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError("", hata);
        }

        await FormListeleriniHazirlaAsync();
        ViewData["Randevu"] = randevu;
        return View(vm);
    }

    // GET /Randevu/Sil/5 — iptal onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await SahibininRandevulari()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        return View(randevu);
    }

    // POST /Randevu/SilOnay/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var randevu = await SahibininRandevulari().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        // Üye yalnızca henüz sonuçlanmamış randevusunu iptal edebilir; admin her randevuyu silebilir.
        if (!User.IsInRole(SeedData.RolAdmin) && randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Onaylanmış randevuyu iptal etmek için lütfen klinikle iletişime geçin.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Randevu/Onayla/5 — Admin veya randevunun hekimi.
    [HttpPost]
    [Authorize(Roles = SeedData.RolAdmin + "," + SeedData.RolVeteriner)]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Onayla(int id) => DurumDegistirAsync(id, RandevuDurumu.Onaylandi);

    // POST /Randevu/Reddet/5
    [HttpPost]
    [Authorize(Roles = SeedData.RolAdmin + "," + SeedData.RolVeteriner)]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reddet(int id) => DurumDegistirAsync(id, RandevuDurumu.Reddedildi);

    // GET /Randevu/MuayeneNotu/5
    [Authorize(Roles = SeedData.RolAdmin + "," + SeedData.RolVeteriner)]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var randevu = await HekiminRandevusuAsync(id);
        if (randevu is null)
            return NotFound();

        ViewData["Randevu"] = randevu;
        return View(new MuayeneNotuVM { MuayeneNotu = randevu.MuayeneNotu ?? "" });
    }

    // POST /Randevu/MuayeneNotu/5
    [HttpPost]
    [Authorize(Roles = SeedData.RolAdmin + "," + SeedData.RolVeteriner)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(int id, MuayeneNotuVM vm)
    {
        var randevu = await HekiminRandevusuAsync(id);
        if (randevu is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var hata = await _randevuServisi.MuayeneNotuKaydetAsync(randevu, vm.MuayeneNotu);
            if (hata is null)
            {
                TempData["Mesaj"] = "Muayene notu kaydedildi, randevu tamamlandı.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError("", hata);
        }

        ViewData["Randevu"] = randevu;
        return View(vm);
    }

    // Onay ve red için ortak kısım.
    private async Task<IActionResult> DurumDegistirAsync(int id, RandevuDurumu yeniDurum)
    {
        var randevu = await HekiminRandevusuAsync(id);
        if (randevu is null)
            return NotFound();

        var hata = await _randevuServisi.DurumDegistirAsync(randevu, yeniDurum);
        if (hata is null)
            TempData["Mesaj"] = $"Randevu {yeniDurum.Yazi().ToLower()}.";
        else
            TempData["Hata"] = hata;

        return RedirectToAction(nameof(Detay), new { id });
    }

    // Hekim yalnızca kendi randevusunu, admin hepsini bulur (KullaniciyaGore filtresi).
    private Task<Randevu?> HekiminRandevusuAsync(int id)
        => _db.Randevular
            .KullaniciyaGore(User)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

    // Randevuyu değiştirip iptal edebilecek olanlar: hayvanın sahibi ve admin.
    private IQueryable<Randevu> SahibininRandevulari()
    {
        if (User.IsInRole(SeedData.RolAdmin))
            return _db.Randevular;

        var kullaniciId = User.KullaniciId();
        return _db.Randevular.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
    }

    // Formdaki açılır listeler (SelectList → <select> seçenekleri).
    private async Task FormListeleriniHazirlaAsync()
    {
        var kullaniciId = User.KullaniciId();

        var hayvanlar = await _db.EvcilHayvanlar
            .Where(h => h.SahipId == kullaniciId)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        ViewData["Hayvanlar"] = new SelectList(hayvanlar, "Id", "Ad");

        // Listede görünen metin: "Genel Muayene (30 dk, 600,00 TL)".
        // Metni bellekte oluşturuyoruz ki ücret Türkçe biçimde (N2) yazılsın.
        var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewData["Hizmetler"] = new SelectList(
            hizmetler.Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} TL)" }), "Id", "Metin");

        var veterinerler = await _db.Veterinerler.OrderBy(v => v.Ad).ToListAsync();
        ViewData["Veterinerler"] = new SelectList(veterinerler.Select(v => new { v.Id, Metin = $"{v.TamAd} – {v.UzmanlikAlani}" }), "Id", "Metin");
    }
}
