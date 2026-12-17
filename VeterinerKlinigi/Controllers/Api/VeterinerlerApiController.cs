using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// REST API: hekimler. Herkese açık (giriş gerekmez), çünkü hekim listesi gizli bilgi değil.
// [ApiController]: model doğrulaması başarısızsa otomatik 400 döner, gövdeyi JSON'dan okur.
// Dönen veri entity değil DTO'dur.
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly RandevuServisi _randevuServisi;

    public VeterinerlerApiController(ApplicationDbContext db, RandevuServisi randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    // GET /api/veterinerler
    // GET /api/veterinerler?hizmetId=3          → yalnızca o hizmeti verenler
    // GET /api/veterinerler?uzmanlik=cerrahi    → uzmanlık alanında "cerrahi" geçenler
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(int? hizmetId, string? uzmanlik)
    {
        // LINQ ile filtreleme: koşullar IQueryable'a eklenir, sorgu ToListAsync'te veritabanında çalışır.
        var sorgu = _db.Veterinerler.AsQueryable();

        if (hizmetId is not null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.UzmanlikAlani.ToLower().Contains(uzmanlik.ToLower()));

        // Select ile doğrudan DTO'ya çeviriyoruz; veritabanından yalnızca gereken sütunlar gelir.
        var liste = await sorgu
            .OrderBy(v => v.Ad)
            .Select(v => new VeterinerDto(
                v.Id,
                "Dr. " + v.Ad + " " + v.Soyad,
                v.UzmanlikAlani,
                v.Telefon,
                v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()))
            .ToListAsync();

        return Ok(liste); // 200
    }

    // GET /api/veterinerler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var dto = await _db.Veterinerler
            .Where(v => v.Id == id)
            .Select(v => new VeterinerDto(
                v.Id,
                "Dr. " + v.Ad + " " + v.Soyad,
                v.UzmanlikAlani,
                v.Telefon,
                v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();

        if (dto is null)
            return NotFound(); // 404

        return Ok(dto);
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
    // Seçilen tarihte, seçilen hizmet için uygun hekimler ve boş saatleri.
    // Randevu alma sayfası da boş saatleri bu uçtan (jQuery ile) çeker.
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunHekimler(int hizmetId, DateOnly? tarih, int? veterinerId)
    {
        if (tarih is null)
            return BadRequest(new { hata = "tarih parametresi gerekli (yyyy-MM-dd)." }); // 400

        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { hata = "Hizmet bulunamadı." }); // 404

        return Ok(await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value, veterinerId));
    }
}
