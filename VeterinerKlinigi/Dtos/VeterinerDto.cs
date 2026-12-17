namespace VeterinerKlinigi.Dtos;

// DTO (Data Transfer Object): API'nin dışarıya döndürdüğü veri.
// Entity'yi (Veteriner) doğrudan döndürmüyoruz; aksi halde KullaniciId gibi iç alanlar
// ve ilişkiler (Randevular...) de JSON'a girerdi. DTO'da sadece göstermek istediklerimiz var.
// "record" kısa sınıf yazımıdır: parantez içindeki her parametre bir özellik olur.
public record VeterinerDto(int Id, string AdSoyad, string UzmanlikAlani, string? Telefon, List<string> Hizmetler);
