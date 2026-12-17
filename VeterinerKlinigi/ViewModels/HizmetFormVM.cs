using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Hizmet ekleme ve düzenleme formu.
// Sayılar bilerek nullable (int?, decimal?): boş bırakılan kutu null gelir ve [Required] onu yakalar.
// int olsaydı boş kutu 0 olarak bağlanır, "boş bırakılamaz" mesajı hiç çıkmazdı.
public class HizmetFormVM
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = "";

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int? SureDakika { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Range(0, 100000, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal? Ucret { get; set; }
}
