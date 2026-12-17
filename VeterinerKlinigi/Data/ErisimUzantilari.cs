using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

// Yetkilendirmenin kalbi: "Bu kullanıcı hangi kayıtları görebilir?"
//
// Sayfalarda kayıt her zaman şu şekilde aranır:
//     _db.EvcilHayvanlar.KullaniciyaGore(User).FirstOrDefaultAsync(h => h.Id == id)
// Üye adres çubuğunda id'yi başka bir hayvanın id'siyle değiştirirse, o hayvan bu filtreden
// geçmediği için sonuç null olur ve sayfa 404 döner. Başkasının verisi hiç sorgulanmamış olur.
//
// Aynı filtreler MVC sayfaları, REST API ve MCP araçlarında ortak kullanılır.
public static class ErisimUzantilari
{
    public static string? KullaniciId(this ClaimsPrincipal kullanici)
        => kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

    // Admin: bütün hayvanlar
    // Veteriner: kendisinden randevu almış hayvanlar
    // Üye: yalnızca kendi hayvanları
    public static IQueryable<EvcilHayvan> KullaniciyaGore(this IQueryable<EvcilHayvan> sorgu, ClaimsPrincipal kullanici)
    {
        var id = kullanici.KullaniciId();

        if (kullanici.IsInRole(SeedData.RolAdmin))
            return sorgu;

        if (kullanici.IsInRole(SeedData.RolVeteriner))
            return sorgu.Where(h => h.Randevular.Any(r => r.Veteriner!.KullaniciId == id));

        return sorgu.Where(h => h.SahipId == id);
    }

    // Admin: bütün randevular
    // Veteriner: kendisine alınmış randevular
    // Üye: kendi hayvanlarının randevuları
    public static IQueryable<Randevu> KullaniciyaGore(this IQueryable<Randevu> sorgu, ClaimsPrincipal kullanici)
    {
        var id = kullanici.KullaniciId();

        if (kullanici.IsInRole(SeedData.RolAdmin))
            return sorgu;

        if (kullanici.IsInRole(SeedData.RolVeteriner))
            return sorgu.Where(r => r.Veteriner!.KullaniciId == id);

        return sorgu.Where(r => r.EvcilHayvan!.SahipId == id);
    }
}
