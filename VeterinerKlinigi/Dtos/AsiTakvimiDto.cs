namespace VeterinerKlinigi.Dtos;

// Bir hayvanın aşı geçmişi ve sonraki doz tarihi bugünden sonra olan (yaklaşan) aşıları.
public record AsiTakvimiDto(int HayvanId, string HayvanAdi, string Tur, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record AsiDto(string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);
