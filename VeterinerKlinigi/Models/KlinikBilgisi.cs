using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Uygulama tek bir klinik için yazıldı (ödev buna izin veriyor).
// Bu tabloda tek satır vardır (Id = 1); admin panelinden düzenlenir.
public class KlinikBilgisi
{
    public int Id { get; set; }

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

    // Kliniğin açık olduğu saatler. Hekim müsaitlikleri bu aralığın dışına taşamaz.
    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; }
}
