using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    // Küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.
    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Phone]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [EmailAddress]
    [StringLength(100)]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }
}
