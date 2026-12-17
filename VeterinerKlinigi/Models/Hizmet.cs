using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Klinikte sunulan hizmet: muayene, aşı, kısırlaştırma, diş temizliği vb.
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = "";

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // Randevu çakışma hesabında kullanılır: randevunun bitişi = başlangıç + bu süre.
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    // Çoka-çok ilişki: bir hizmeti birden çok hekim verebilir.
    // Ara tablonun (VeterinerHizmet) sınıfını yazmıyoruz; EF Core kendisi oluşturur.
    public List<Veteriner> Veterinerler { get; set; } = [];
}
