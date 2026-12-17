using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Services;

// Aşı takvimi: hem REST API (/api/hayvanlar/5/asilar) hem de MCP aracı (asi_takvimi) bunu kullanır.
public class AsiServisi
{
    private readonly ApplicationDbContext _db;

    public AsiServisi(ApplicationDbContext db)
    {
        _db = db;
    }

    // Kullanıcının görebildiği hayvanların aşı takvimi.
    // hayvanId veya hayvanAdi verilirse sonuç o hayvana daraltılır.
    public async Task<List<AsiTakvimiDto>> TakvimGetirAsync(ClaimsPrincipal kullanici, int? hayvanId = null, string? hayvanAdi = null)
    {
        // IQueryable: sorgu burada henüz çalışmaz, koşulları ekledikçe büyür.
        var sorgu = _db.EvcilHayvanlar
            .KullaniciyaGore(kullanici)
            .Include(h => h.AsiKayitlari)
            .AsQueryable();

        if (hayvanId is not null)
            sorgu = sorgu.Where(h => h.Id == hayvanId);

        if (!string.IsNullOrWhiteSpace(hayvanAdi))
        {
            var ad = hayvanAdi.Trim().ToLower();
            sorgu = sorgu.Where(h => h.Ad.ToLower() == ad);
        }

        // Sorgu veritabanına burada, ToListAsync ile gider.
        var hayvanlar = await sorgu.OrderBy(h => h.Ad).ToListAsync();
        var bugun = DateTime.Today;

        // Bundan sonrası bellekte: her hayvanı DTO'ya çeviriyoruz.
        return hayvanlar.Select(h => new AsiTakvimiDto(
            h.Id,
            h.Ad,
            h.Tur,
            Gecmis: h.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiDto(a.AsiAdi, DateOnly.FromDateTime(a.YapildigiTarih), Tarih(a.SonrakiDozTarihi)))
                .ToList(),
            Yaklasan: h.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiDto(a.AsiAdi, DateOnly.FromDateTime(a.YapildigiTarih), Tarih(a.SonrakiDozTarihi)))
                .ToList()
        )).ToList();
    }

    private static DateOnly? Tarih(DateTime? deger)
        => deger is null ? null : DateOnly.FromDateTime(deger.Value);
}
