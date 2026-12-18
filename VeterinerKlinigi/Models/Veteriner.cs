using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = "";

    // Küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = "";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    // Hekimin sisteme giriş yaptığı kullanıcı hesabı (Veteriner rolünde).
    // Hesabı olmayan hekim de tanımlanabilir, bu yüzden boş bırakılabilir.
    public string? KullaniciId { get; set; }
    public IdentityUser? Kullanici { get; set; }

    // Çoka-çok ilişkinin diğer tarafı: hekimin verebildiği hizmetler.
    public List<Hizmet> Hizmetler { get; set; } = [];

    // Bire-çok: hekimin haftalık çalışma saatleri ve randevuları.
    public List<Musaitlik> Musaitlikler { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];

    // Sayfalarda "Dr. Elif Korkmaz" diye göstermek için. Veritabanında sütunu yoktur.
    public string TamAd => $"Dr. {Ad} {Soyad}";
}
