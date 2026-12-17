using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Giriş formunun alanları.
public class GirisVM
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    // Giriş sonrası dönülecek sayfa (ör. giriş isteyen bir sayfadan gelindiyse).
    public string? DonusAdresi { get; set; }
}
