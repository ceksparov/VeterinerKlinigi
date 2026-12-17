namespace VeterinerKlinigi.Dtos;

// Hizmet türüne göre randevu sayısı ve ciro (onaylanan + tamamlanan randevular).
public record HizmetRaporDto(string Hizmet, int RandevuSayisi, decimal Ciro);
