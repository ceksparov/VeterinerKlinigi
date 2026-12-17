using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Randevu alma formu. Tarih ve saat ayrı kutularda seçilir, controller ikisini birleştirir.
// Çakışma, müsaitlik gibi kurallar burada değil, RandevuServisi'nde kontrol edilir.
public class RandevuFormVM
{
    [Required(ErrorMessage = "{0} seçilmelidir.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} seçilmelidir.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "{0} seçilmelidir.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "{0} seçilmelidir.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "{0} seçilmelidir.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }
}
