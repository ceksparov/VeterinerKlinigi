using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Hekime çalışma aralığı ekleme formu.
// IValidatableObject: iki alana birlikte bakan kurallar Validate metoduna yazılır.
public class MusaitlikFormVM : IValidatableObject
{
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "{0} seçilmelidir.")]
    [Display(Name = "Gün")]
    public DayOfWeek? Gun { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly? BaslangicSaati { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly? BitisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BaslangicSaati >= BitisSaati)
            yield return new ValidationResult("Bitiş saati başlangıç saatinden sonra olmalıdır.", [nameof(BitisSaati)]);
    }
}
