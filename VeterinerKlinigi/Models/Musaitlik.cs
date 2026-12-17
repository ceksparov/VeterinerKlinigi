using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace VeterinerKlinigi.Models;

// Hekimin haftalık çalışma aralığı. Örnek: Pazartesi 09:00 - 12:00.
// Bir hekimin aynı gün için birden çok aralığı olabilir (öğle arası gibi).
// Randevular yalnızca bu aralıkların içine alınabilir.
public class Musaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; }

    // DayOfWeek.Monday → "Pazartesi". Türkçe gün adını .NET'in tr-TR takviminden alır.
    public static string GunAdi(DayOfWeek gun)
        => new CultureInfo("tr-TR").DateTimeFormat.GetDayName(gun);
}
