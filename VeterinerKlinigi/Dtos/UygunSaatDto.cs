namespace VeterinerKlinigi.Dtos;

// Bir hekimin seçilen gün ve hizmet için boş olan başlangıç saatleri ("09:00", "09:15" ...).
public record UygunSaatDto(int VeterinerId, string Veteriner, List<string> Saatler);
