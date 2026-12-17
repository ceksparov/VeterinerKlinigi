using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Aşı kaydı ekleme ve düzenleme formu.
public class AsiKaydiFormVM : IValidatableObject
{
    // Kaydın hangi hayvana ait olduğu. Controller, kullanıcının bu hayvana erişimi var mı diye kontrol eder.
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime? YapildigiTarih { get; set; }

    // Tek dozluk aşılarda boş bırakılır.
    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapildigiTarih > DateTime.Today)
            yield return new ValidationResult("Yapıldığı tarih ileri bir tarih olamaz.", [nameof(YapildigiTarih)]);

        if (SonrakiDozTarihi is not null && SonrakiDozTarihi <= YapildigiTarih)
            yield return new ValidationResult("Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.", [nameof(SonrakiDozTarihi)]);
    }
}
