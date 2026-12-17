namespace VeterinerKlinigi.Models;

// Randevu "Bekliyor" olarak oluşur. Admin veya ilgili hekim onaylar ya da reddeder.
// Hekim muayene notunu girince randevu "Tamamlandi" olur.
// Veritabanında sayı olarak tutulur (Bekliyor = 0, Onaylandi = 1 ...).
public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi
}

// Enum değerinin ekranda görünecek Türkçe karşılığı.
// Kullanımı: randevu.Durum.Yazi()  →  "Onaylandı"
public static class RandevuDurumuUzantilari
{
    public static string Yazi(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => durum.ToString()
    };
}
