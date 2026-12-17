using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// REST API: randevular. Yalnızca giriş yapmış kullanıcı, yalnızca kendi randevuları.
[ApiController]
[Route("api/randevular")]
[Authorize(Policy = "ApiKullanicisi")]
public class RandevularApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly RandevuServisi _randevuServisi;

    public RandevularApiController(ApplicationDbContext db, RandevuServisi randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    // GET /api/randevular
    // GET /api/randevular?durum=Bekliyor
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum)
    {
        var sorgu = _db.Randevular.KullaniciyaGore(User);

        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        var randevular = await sorgu
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .OrderBy(r => r.Baslangic)
            .ToListAsync();

        return Ok(randevular.Select(DtoyaCevir).ToList());
    }

    // GET /api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _db.Randevular
            .KullaniciyaGore(User)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null)
            return NotFound(new { hata = "Randevu bulunamadı." }); // 404

        return Ok(DtoyaCevir(randevu)); // 200
    }

    // POST /api/randevular   gövde: { "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-21T10:30" }
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
    {
        // Eksik alan varsa buraya hiç gelinmez: [ApiController] otomatik 400 döner.
        var (randevu, hata) = await _randevuServisi.OlusturAsync(
            User, dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Baslangic!.Value);

        if (hata is not null)
            return BadRequest(new { hata }); // 400: saat uygun değil, nedeni yazıyor

        // 201 Created: yeni kaydın adresi Location başlığında döner (/api/randevular/{id}).
        var olusan = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstAsync(r => r.Id == randevu!.Id);
        return CreatedAtAction(nameof(Getir), new { id = olusan.Id }, DtoyaCevir(olusan));
    }

    private static RandevuDto DtoyaCevir(Randevu r) => new(
        r.Id,
        r.EvcilHayvan!.Ad,
        r.Hizmet!.Ad,
        r.Veteriner!.TamAd,
        r.Baslangic,
        r.Bitis,
        r.SureDakika,
        r.Ucret,
        r.Durum.Yazi());
}
