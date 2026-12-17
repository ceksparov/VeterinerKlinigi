using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Randevu
{
    public int Id { get; set; }

    // Hangi hayvan, hangi hizmet, hangi hekim (üçü de foreign key).
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime Baslangic { get; set; }

    // Bitiş ayrıca saklanıyor: çakışma sorgusu "Baslangic < yeniBitis && Bitis > yeniBaslangic"
    // şeklinde doğrudan veritabanında çalışabilsin diye.
    [Display(Name = "Bitiş")]
    public DateTime Bitis { get; set; }

    // Süre ve ücret, randevu alındığı andaki değerleriyle kopyalanır.
    // Admin hizmetin ücretini sonradan değiştirse bile eski randevunun ücreti değişmez.
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Hekimin randevu tamamlandığında girdiği not.
    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Oluşturulma")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
}
