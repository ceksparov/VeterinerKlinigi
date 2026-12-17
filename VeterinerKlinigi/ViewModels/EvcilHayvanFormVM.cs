using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Evcil hayvan ekleme ve düzenleme formu.
// SahipId formda YOK: sahibi giriş yapan kullanıcıdır, controller'da atanır.
// Böylece kullanıcı formu kurcalayıp hayvanı başkasının adına kaydedemez (over-posting).
public class EvcilHayvanFormVM : IValidatableObject
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = "";

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime? DogumTarihi { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Range(0.01, 500, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi > DateTime.Today)
            yield return new ValidationResult("Doğum tarihi ileri bir tarih olamaz.", [nameof(DogumTarihi)]);
    }
}
