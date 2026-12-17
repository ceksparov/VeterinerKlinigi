using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Klinik bilgileri düzenleme formu (Admin).
public class KlinikFormVM : IValidatableObject
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = "";

    [StringLength(200, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string? Adres { get; set; }

    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Açılış Saati")]
    public TimeOnly? AcilisSaati { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly? KapanisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AcilisSaati >= KapanisSaati)
            yield return new ValidationResult("Kapanış saati açılış saatinden sonra olmalıdır.", [nameof(KapanisSaati)]);
    }
}
