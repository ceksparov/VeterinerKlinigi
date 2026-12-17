using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Hekimin tamamlanan randevu için girdiği not.
public class MuayeneNotuVM
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string MuayeneNotu { get; set; } = "";
}
