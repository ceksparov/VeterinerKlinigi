using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

// MCP (Model Context Protocol) araçları.
// Yapay zekâ asistanı (Claude Desktop, MCP Inspector) bu metotları "araç" olarak görür ve çağırabilir.
// Örnek: kullanıcı "Pamuk'un bir sonraki aşısı ne zaman?" diye sorar, asistan asi_takvimi("Pamuk") çağırır.
//
// - [McpServerTool] metodu araç yapar. Name: aracın adı, ReadOnly: veri değiştirmez.
// - [Description] asistanın aracı ve parametreleri anlaması için yazılan açıklamadır.
// - Her çağrıda bu sınıftan yeni bir nesne oluşturulur; kurucudaki servisler DI'dan gelir.
// - İş kuralları burada değil, servislerde (RandevuServisi, AsiServisi). MVC ve API de aynılarını kullanır.
// - /mcp ucu Program.cs'te RequireAuthorization ile korunur; araçlar yalnızca isteği yapan
//   kullanıcının verisini döndürür (KullaniciyaGore filtresi).
[McpServerToolType]
public class KlinikAraclari
{
    private readonly ApplicationDbContext _db;
    private readonly RandevuServisi _randevuServisi;
    private readonly AsiServisi _asiServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KlinikAraclari(
        ApplicationDbContext db,
        RandevuServisi randevuServisi,
        AsiServisi asiServisi,
        IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _randevuServisi = randevuServisi;
        _asiServisi = asiServisi;
        _httpContextAccessor = httpContextAccessor;
    }

    // İsteği yapan kullanıcı (MCP anahtarından çözülen kimlik).
    private ClaimsPrincipal Kullanici => _httpContextAccessor.HttpContext!.User;

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinikte sunulan hizmetleri id, süre ve ücretleriyle listeler. Diğer araçlardaki hizmetId buradan öğrenilir.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

        var metin = new StringBuilder();
        foreach (var h in hizmetler)
            metin.AppendLine($"- id {h.Id}: {h.Ad}, {h.SureDakika} dakika, {h.Ucret:N2} TL");
        return metin.ToString();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen gün ve hizmet için boş olan hekimleri ve başlangıç saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin id'si (hizmetleri_listele ile öğrenilir).")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalı. Örnek: 2026-12-21";

        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return $"{hizmetId} id'li bir hizmet yok. hizmetleri_listele ile kontrol edin.";

        var uygunlar = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun);
        if (uygunlar.Count == 0)
            return $"{gun:dd.MM.yyyy} {Musaitlik.GunAdi(gun.DayOfWeek)} günü '{hizmet.Ad}' için boş saat yok.";

        var metin = new StringBuilder($"{gun:dd.MM.yyyy} {Musaitlik.GunAdi(gun.DayOfWeek)} - {hizmet.Ad} ({hizmet.SureDakika} dk) için boş saatler:\n");
        foreach (var u in uygunlar)
            metin.AppendLine($"- {u.Veteriner} (veterinerId {u.VeterinerId}): {string.Join(", ", u.Saatler)}");
        return metin.ToString();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanının geçmiş aşılarını ve yaklaşan (sonraki doz tarihi gelmemiş) aşılarını döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        var takvimler = await _asiServisi.TakvimGetirAsync(Kullanici, hayvanAdi: hayvanAdi);
        if (takvimler.Count == 0)
            return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

        var metin = new StringBuilder();
        foreach (var t in takvimler)
        {
            metin.AppendLine($"{t.HayvanAdi} ({t.Tur})");

            metin.AppendLine("Yaklaşan aşılar:");
            if (t.Yaklasan.Count == 0)
                metin.AppendLine("- Yok");
            foreach (var a in t.Yaklasan)
                metin.AppendLine($"- {a.AsiAdi}: {a.SonrakiDozTarihi:dd.MM.yyyy}");

            metin.AppendLine("Geçmiş aşılar:");
            foreach (var a in t.Gecmis)
                metin.AppendLine($"- {a.AsiAdi}: {a.YapildigiTarih:dd.MM.yyyy}");
        }
        return metin.ToString();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Evcil hayvan için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse randevu oluşturulmaz ve nedeni açıklanır.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Hizmetin id'si.")] int hizmetId,
        [Description("Hekimin id'si (uygun_saatler sonucunda yazar).")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd biçiminde.")] string tarih,
        [Description("Saat, HH:mm biçiminde. Örnek: 10:30")] string saat)
    {
        if (!DateTime.TryParseExact($"{tarih} {saat}", "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            return "Tarih yyyy-MM-dd, saat HH:mm biçiminde olmalı.";

        var ad = hayvanAdi.Trim().ToLower();
        var hayvan = await _db.EvcilHayvanlar
            .KullaniciyaGore(Kullanici)
            .FirstOrDefaultAsync(h => h.Ad.ToLower() == ad);
        if (hayvan is null)
            return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

        // Kuralların hepsi (müsaitlik, çakışma, hizmet süresi) serviste kontrol edilir.
        var (randevu, hata) = await _randevuServisi.OlusturAsync(Kullanici, hayvan.Id, hizmetId, veterinerId, baslangic);
        if (hata is not null)
            return $"Randevu oluşturulamadı: {hata}";

        return $"Randevu oluşturuldu (no {randevu!.Id}). {hayvan.Ad}, {randevu.Baslangic:dd.MM.yyyy HH:mm} - {randevu.Bitis:HH:mm}, " +
               $"{randevu.Ucret:N2} TL. Durum: Bekliyor (klinik onayladığında kesinleşir).";
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının bugünden sonraki randevularını durumlarıyla listeler.")]
    public async Task<string> Randevularim()
    {
        var randevular = await _db.Randevular
            .KullaniciyaGore(Kullanici)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.Baslangic >= DateTime.Today)
            .OrderBy(r => r.Baslangic)
            .ToListAsync();

        if (randevular.Count == 0)
            return "Yaklaşan randevunuz yok.";

        var metin = new StringBuilder();
        foreach (var r in randevular)
            metin.AppendLine($"- {r.Baslangic:dd.MM.yyyy HH:mm}: {r.EvcilHayvan!.Ad}, {r.Hizmet!.Ad}, {r.Veteriner!.TamAd} ({r.Durum.Yazi()})");
        return metin.ToString();
    }
}
