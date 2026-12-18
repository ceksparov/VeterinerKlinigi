using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

// Uygulama ilk açıldığında veritabanını oluşturur, rolleri ve admin hesabını ekler.
// Veritabanı boşsa sunumda gösterebilmek için örnek hekim, üye, hayvan ve randevular da ekler.
// (Hizmetler ve klinik bilgisi HasData ile ApplicationDbContext'te eklenir.)
public static class SeedData
{
    public const string RolAdmin = "Admin";
    public const string RolVeteriner = "Veteriner";
    public const string RolUye = "Uye";

    private const string AdminEmail = "b211210048@sakarya.edu.tr";
    private const string OrnekSifre = "sau";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        // Bekleyen migration'ları uygular; veritabanı dosyası yoksa oluşturur.
        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { RolAdmin, RolVeteriner, RolUye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        var userManager = provider.GetRequiredService<UserManager<IdentityUser>>();
        await KullaniciOlusturAsync(userManager, AdminEmail, RolAdmin);

        // Örnek veriler yalnızca bir kez, hiç hekim yokken eklenir.
        if (!await db.Veterinerler.AnyAsync())
            await OrnekVerileriEkleAsync(db, userManager);
    }

    // Kullanıcı yoksa oluşturur ve role ekler; varsa olanı döndürür.
    private static async Task<IdentityUser> KullaniciOlusturAsync(UserManager<IdentityUser> userManager, string email, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);
        if (kullanici is not null)
            return kullanici;

        kullanici = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var sonuc = await userManager.CreateAsync(kullanici, OrnekSifre);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException($"{email} oluşturulamadı: " +
                string.Join(", ", sonuc.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }

    private static async Task OrnekVerileriEkleAsync(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        var hizmetler = await db.Hizmetler.ToListAsync();
        Hizmet HizmetBul(string ad) => hizmetler.First(h => h.Ad == ad);

        // --- Hekimler ve hesapları ---
        var hekim1Hesap = await KullaniciOlusturAsync(userManager, "elif.korkmaz@whiskers.com", RolVeteriner);
        var hekim2Hesap = await KullaniciOlusturAsync(userManager, "burak.aydin@whiskers.com", RolVeteriner);

        var hekim1 = new Veteriner
        {
            Ad = "Elif", Soyad = "Korkmaz", UzmanlikAlani = "Küçük Hayvan Hekimliği",
            Telefon = "0532 418 27 63", Email = hekim1Hesap.Email, KullaniciId = hekim1Hesap.Id,
            Hizmetler = [HizmetBul("Genel Muayene"), HizmetBul("Aşı Uygulaması"), HizmetBul("Diş Temizliği")]
        };
        var hekim2 = new Veteriner
        {
            Ad = "Burak", Soyad = "Aydın", UzmanlikAlani = "Cerrahi",
            Telefon = "0541 736 52 09", Email = hekim2Hesap.Email, KullaniciId = hekim2Hesap.Id,
            Hizmetler = [HizmetBul("Genel Muayene"), HizmetBul("Kısırlaştırma"), HizmetBul("Tıraş ve Bakım")]
        };

        // Elif Hanım hafta içi 09:00-12:00 ve 13:00-17:00 (öğle arası var).
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            hekim1.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new(9, 0), BitisSaati = new(12, 0) });
            hekim1.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new(13, 0), BitisSaati = new(17, 0) });
        }
        // Burak Bey salı, perşembe ve cumartesi 10:00-16:00.
        foreach (var gun in new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday })
            hekim2.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new(10, 0), BitisSaati = new(16, 0) });

        db.Veterinerler.AddRange(hekim1, hekim2);

        // --- Örnek üye ve hayvanları ---
        var uye = await KullaniciOlusturAsync(userManager, "uye@ornek.com", RolUye);
        var bugun = DateTime.Today;

        var pamuk = new EvcilHayvan
        {
            Ad = "Pamuk", Tur = "Kedi", Irk = "Van Kedisi", DogumTarihi = bugun.AddYears(-3), Kilo = 4.2m, SahipId = uye.Id,
            AsiKayitlari =
            [
                new AsiKaydi { AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(20) },
                new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-5), SonrakiDozTarihi = bugun.AddMonths(7) },
                new AsiKaydi { AsiAdi = "İç Parazit", YapildigiTarih = bugun.AddMonths(-2) }
            ]
        };
        var karabas = new EvcilHayvan
        {
            Ad = "Karabaş", Tur = "Köpek", Irk = "Kangal", DogumTarihi = bugun.AddYears(-5), Kilo = 48.5m, SahipId = uye.Id,
            AsiKayitlari =
            [
                new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-10), SonrakiDozTarihi = bugun.AddMonths(2) }
            ]
        };
        db.EvcilHayvanlar.AddRange(pamuk, karabas);

        // --- Randevular: biri geçmişte tamamlanmış, biri onay bekliyor ---
        var muayene = HizmetBul("Genel Muayene");
        var asi = HizmetBul("Aşı Uygulaması");
        var gecmis = SonrakiGun(bugun.AddDays(-14), DayOfWeek.Monday).AddHours(10);
        var gelecek = SonrakiGun(bugun.AddDays(1), DayOfWeek.Wednesday).AddHours(14);

        db.Randevular.AddRange(
            new Randevu
            {
                EvcilHayvan = pamuk, Hizmet = muayene, Veteriner = hekim1,
                Baslangic = gecmis, Bitis = gecmis.AddMinutes(muayene.SureDakika),
                SureDakika = muayene.SureDakika, Ucret = muayene.Ucret,
                Durum = RandevuDurumu.Tamamlandi,
                MuayeneNotu = "Genel durumu iyi. Kilosu normal. Diş taşı başlangıcı var, 6 ay sonra kontrol önerildi."
            },
            new Randevu
            {
                EvcilHayvan = pamuk, Hizmet = asi, Veteriner = hekim1,
                Baslangic = gelecek, Bitis = gelecek.AddMinutes(asi.SureDakika),
                SureDakika = asi.SureDakika, Ucret = asi.Ucret,
                Durum = RandevuDurumu.Bekliyor
            });

        await db.SaveChangesAsync();
    }

    // Verilen tarihten itibaren istenen haftanın gününe denk gelen ilk tarih.
    private static DateTime SonrakiGun(DateTime tarih, DayOfWeek gun)
    {
        while (tarih.DayOfWeek != gun)
            tarih = tarih.AddDays(1);
        return tarih;
    }
}
