using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

// Admin panelinde gösterilen özet bilgiler.
public class AdminPanelVM
{
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }

    public List<Randevu> BekleyenRandevular { get; set; } = [];
    public List<HizmetRaporDto> HizmetRaporu { get; set; } = [];
    public KlinikBilgisi? Klinik { get; set; }
}
