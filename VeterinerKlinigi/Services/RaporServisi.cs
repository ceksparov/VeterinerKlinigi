using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Admin panelindeki rapor tablosu ve /api/raporlar/hizmetler aynı sorguyu kullanır.
public class RaporServisi
{
    private readonly ApplicationDbContext _db;

    public RaporServisi(ApplicationDbContext db)
    {
        _db = db;
    }

    // Hizmet türüne göre randevu sayısı ve ciro.
    // Sadece onaylanan ve tamamlanan randevular sayılır (bekleyen/reddedilen ciro getirmez).
    public async Task<List<HizmetRaporDto>> HizmetRaporuAsync(DateOnly? baslangic = null, DateOnly? bitis = null)
    {
        var sorgu = _db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi);

        if (baslangic is not null)
            sorgu = sorgu.Where(r => r.Baslangic >= baslangic.Value.ToDateTime(TimeOnly.MinValue));

        // Bitiş günü de dahil olsun diye ertesi günün başından küçük olanları alıyoruz.
        if (bitis is not null)
            sorgu = sorgu.Where(r => r.Baslangic < bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        // GroupBy: randevuları hizmet adına göre gruplar, her grup için sayı ve toplam hesaplanır.
        var rapor = await sorgu
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetRaporDto(g.Key, g.Count(), g.Sum(r => r.Ucret)))
            .ToListAsync();

        // SQLite decimal sütunlarda ORDER BY yapamadığı için sıralamayı bellekte yapıyoruz.
        return rapor.OrderByDescending(r => r.Ciro).ToList();
    }
}
