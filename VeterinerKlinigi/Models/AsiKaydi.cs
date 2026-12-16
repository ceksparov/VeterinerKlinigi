using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = "";

    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime YapildigiTarih { get; set; }

    // Tek dozluk aşılarda boş kalabilir.
    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    // Foreign key + navigation: kaydın ait olduğu hayvan.
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
}
