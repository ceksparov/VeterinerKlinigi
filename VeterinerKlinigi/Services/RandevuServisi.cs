using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Randevuyla ilgili bütün iş kuralları burada, TEK YERDE yazılıdır.
// RandevuController (MVC sayfaları), RandevuApiController (REST API) ve KlinikAraclari (MCP)
// bu sınıfı kullanır. Böylece çakışma kuralı değişirse yalnızca burası değişir.
// Program.cs'te AddScoped ile kaydedildi; her request'e yeni bir nesne verilir.
public class RandevuServisi
{
    // Uygun saatler bu aralıkla listelenir: 09:00, 09:15, 09:30 ...
    private const int SaatAraligiDakika = 15;

    private readonly ApplicationDbContext _db;

    public RandevuServisi(ApplicationDbContext db)
    {
        _db = db;
    }

    // Randevu verilebilir mi? Verilebilirse null, verilemezse nedenini döndürür.
    // haricRandevuId: randevu düzenlenirken kendisiyle çakışmış sayılmasın diye.
    public async Task<string?> UygunDegilseNedeniAsync(
        int veterinerId, int hizmetId, int evcilHayvanId, DateTime baslangic, int? haricRandevuId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return "Seçilen hizmet bulunamadı.";

        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner is null)
            return "Seçilen hekim bulunamadı.";

        // Kural 1: Hekim bu hizmeti veriyor olmalı.
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            return $"{veteriner.TamAd} '{hizmet.Ad}' hizmetini vermiyor.";

        // Kural 2: Geçmişe randevu alınamaz.
        if (baslangic <= DateTime.Now)
            return "Geçmiş bir tarih veya saate randevu alınamaz.";

        // Hizmet süresi çakışma hesabına dahil: randevu başlangıçtan süre kadar sonra biter.
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        // Kural 3: Randevunun tamamı hekimin o günkü çalışma aralıklarından birinin içinde olmalı.
        var bas = TimeOnly.FromDateTime(baslangic);
        var bit = TimeOnly.FromDateTime(bitis);
        var musait = bitis.Date == baslangic.Date && veteriner.Musaitlikler.Any(m =>
            m.Gun == baslangic.DayOfWeek && m.BaslangicSaati <= bas && bit <= m.BitisSaati);
        if (!musait)
            return $"{veteriner.TamAd} {Musaitlik.GunAdi(baslangic.DayOfWeek)} {bas:HH\\:mm} - {bit:HH\\:mm} " +
                   $"arasında müsait değil ({hizmet.Ad} {hizmet.SureDakika} dakika sürüyor).";

        // Kural 4: Hekimin başka bir randevusuyla çakışmamalı.
        // İki aralık şu durumda çakışır: biri, diğeri bitmeden başlıyorsa.
        //     mevcut.Baslangic < yeni.Bitis  VE  mevcut.Bitis > yeni.Baslangic
        // Reddedilen ve tamamlanan randevular saati meşgul etmez.
        var hekimCakisan = await AktifRandevular()
            .Where(r => r.VeterinerId == veterinerId && r.Id != haricRandevuId)
            .Where(r => r.Baslangic < bitis && r.Bitis > baslangic)
            .FirstOrDefaultAsync();
        if (hekimCakisan is not null)
            return $"{veteriner.TamAd} {hekimCakisan.Baslangic:HH\\:mm} - {hekimCakisan.Bitis:HH\\:mm} arasında " +
                   "başka bir randevuda. Lütfen başka bir saat seçin.";

        // Kural 5: Aynı hayvanın aynı saatlerde başka bir randevusu olmamalı.
        var hayvanCakisan = await AktifRandevular()
            .Where(r => r.EvcilHayvanId == evcilHayvanId && r.Id != haricRandevuId)
            .AnyAsync(r => r.Baslangic < bitis && r.Bitis > baslangic);
        if (hayvanCakisan)
            return "Bu evcil hayvanın aynı saatlerde başka bir randevusu var.";

        return null;
    }

    // Seçilen gün ve hizmet için hekimlerin boş başlangıç saatlerini listeler.
    // veterinerId verilirse yalnızca o hekime bakılır.
    public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return [];

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        // Hizmeti veren hekimleri; o günkü çalışma aralıkları ve o günkü aktif randevularıyla
        // birlikte TEK sorguda getiriyoruz (filtered Include). Döngü içinde sorgu yazmıyoruz.
        var veterinerler = await _db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek))
            .Include(v => v.Randevular.Where(r =>
                r.Baslangic >= gunBasi && r.Baslangic < gunSonu &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)))
            .OrderBy(v => v.Ad)
            .ToListAsync();

        var sonuc = new List<UygunSaatDto>();

        foreach (var veteriner in veterinerler)
        {
            var saatler = new List<string>();

            foreach (var aralik in veteriner.Musaitlikler.OrderBy(m => m.BaslangicSaati))
            {
                // Saatleri dakika cinsinden sayıyoruz: 09:00 → 540, 12:00 → 720.
                var aralikBasi = (int)aralik.BaslangicSaati.ToTimeSpan().TotalMinutes;
                var aralikSonu = (int)aralik.BitisSaati.ToTimeSpan().TotalMinutes;

                // Hizmet süresi aralığın sonuna sığdığı sürece 15'er dakika ilerle.
                for (var dakika = aralikBasi; dakika + hizmet.SureDakika <= aralikSonu; dakika += SaatAraligiDakika)
                {
                    var baslangic = gunBasi.AddMinutes(dakika);
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                    if (baslangic <= DateTime.Now)
                        continue;

                    var dolu = veteriner.Randevular.Any(r => r.Baslangic < bitis && r.Bitis > baslangic);
                    if (!dolu)
                        saatler.Add(baslangic.ToString("HH:mm"));
                }
            }

            if (saatler.Count > 0)
                sonuc.Add(new UygunSaatDto(veteriner.Id, veteriner.TamAd, saatler));
        }

        return sonuc;
    }

    // "Bekliyor" durumunda yeni randevu oluşturur.
    // Başarılıysa (randevu, null), değilse (null, hata nedeni) döner.
    public async Task<(Randevu? Randevu, string? Hata)> OlusturAsync(
        ClaimsPrincipal kullanici, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        // Üye yalnızca kendi hayvanına randevu alabilir (filtre ErisimUzantilari'nda).
        var hayvanVar = await _db.EvcilHayvanlar.KullaniciyaGore(kullanici).AnyAsync(h => h.Id == evcilHayvanId);
        if (!hayvanVar)
            return (null, "Evcil hayvan bulunamadı.");

        var hata = await UygunDegilseNedeniAsync(veterinerId, hizmetId, evcilHayvanId, baslangic);
        if (hata is not null)
            return (null, hata);

        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = baslangic,
            Bitis = baslangic.AddMinutes(hizmet!.SureDakika),
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return (randevu, null);
    }

    // Bekleyen randevunun hekimini veya saatini değiştirir (üye "Düzenle" sayfası).
    public async Task<string?> GuncelleAsync(Randevu randevu, int veterinerId, DateTime yeniBaslangic)
    {
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return "Yalnızca onay bekleyen randevular değiştirilebilir.";

        var hata = await UygunDegilseNedeniAsync(veterinerId, randevu.HizmetId, randevu.EvcilHayvanId, yeniBaslangic, randevu.Id);
        if (hata is not null)
            return hata;

        randevu.VeterinerId = veterinerId;
        randevu.Baslangic = yeniBaslangic;
        randevu.Bitis = yeniBaslangic.AddMinutes(randevu.SureDakika);
        await _db.SaveChangesAsync();
        return null;
    }

    // Onay mekanizması: yalnızca "Bekliyor" durumundaki randevu onaylanır veya reddedilir.
    public async Task<string?> DurumDegistirAsync(Randevu randevu, RandevuDurumu yeniDurum)
    {
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return "Bu randevu zaten sonuçlandırılmış.";

        if (yeniDurum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi))
            return "Geçersiz durum.";

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return null;
    }

    // Hekim muayene notunu girince randevu tamamlanmış olur.
    public async Task<string?> MuayeneNotuKaydetAsync(Randevu randevu, string not)
    {
        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return "Muayene notu yalnızca onaylanmış randevulara girilebilir.";

        randevu.MuayeneNotu = not;
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return null;
    }

    // Saati meşgul eden randevular: bekleyenler ve onaylananlar.
    private IQueryable<Randevu> AktifRandevular()
        => _db.Randevular.Where(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi);
}
