using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// REST API: raporlar (yalnızca Admin).
[ApiController]
[Route("api/raporlar")]
[Authorize(Policy = "ApiKullanicisi", Roles = SeedData.RolAdmin)]
public class RaporlarApiController : ControllerBase
{
    private readonly RaporServisi _raporServisi;

    public RaporlarApiController(RaporServisi raporServisi)
    {
        _raporServisi = raporServisi;
    }

    // GET /api/raporlar/hizmetler
    // GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // Hizmet türüne göre randevu sayısı ve ciro.
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetRaporu(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic > bitis)
            return BadRequest(new { hata = "Başlangıç tarihi bitiş tarihinden sonra olamaz." }); // 400

        return Ok(await _raporServisi.HizmetRaporuAsync(baslangic, bitis));
    }
}
