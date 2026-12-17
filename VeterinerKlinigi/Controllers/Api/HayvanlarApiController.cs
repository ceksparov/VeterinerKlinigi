using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// REST API: evcil hayvanın aşı takvimi.
// "ApiKullanicisi" kuralı: tarayıcıda giriş yapmış olmak veya "Authorization: Bearer <MCP anahtarı>" başlığı.
[ApiController]
[Route("api/hayvanlar")]
[Authorize(Policy = "ApiKullanicisi")]
public class HayvanlarApiController : ControllerBase
{
    private readonly AsiServisi _asiServisi;

    public HayvanlarApiController(AsiServisi asiServisi)
    {
        _asiServisi = asiServisi;
    }

    // GET /api/hayvanlar/asilar — kullanıcının bütün hayvanlarının aşı takvimi
    [HttpGet("asilar")]
    public async Task<ActionResult<List<AsiTakvimiDto>>> TumAsilar()
    {
        return Ok(await _asiServisi.TakvimGetirAsync(User));
    }

    // GET /api/hayvanlar/3/asilar — bir hayvanın aşı geçmişi ve yaklaşan aşıları
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var sonuc = await _asiServisi.TakvimGetirAsync(User, hayvanId: id);

        // Hayvan yoksa VEYA başkasınınsa 404. İkisini ayırt etmiyoruz; böylece başkasının
        // hayvanının var olup olmadığı bile anlaşılamaz.
        if (sonuc.Count == 0)
            return NotFound(new { hata = "Evcil hayvan bulunamadı." });

        return Ok(sonuc[0]);
    }
}
