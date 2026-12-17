namespace VeterinerKlinigi.Dtos;

public record RandevuDto(
    int Id,
    string EvcilHayvan,
    string Hizmet,
    string Veteriner,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    string Durum);
