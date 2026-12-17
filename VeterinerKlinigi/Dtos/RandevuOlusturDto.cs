using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Dtos;

// POST /api/randevular isteğinin gövdesi (JSON).
// [ApiController] bu kurallara uymayan isteğe otomatik olarak 400 Bad Request döner.
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "{0} seçilmelidir.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "{0} seçilmelidir.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "{0} seçilmelidir.")]
    public int VeterinerId { get; set; }

    // Örnek: "2026-12-21T10:30"
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    public DateTime? Baslangic { get; set; }
}
