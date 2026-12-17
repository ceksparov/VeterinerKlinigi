using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

// Kullanıcının MCP istemcisine (Claude Desktop, MCP Inspector) verdiği kişisel anahtar.
// Tarayıcıdaki çerez (cookie) MCP istemcilerinde olmadığı için kimlik bu anahtarla doğrulanır.
// Anahtarın kendisi değil, SHA-256 özeti saklanır: veritabanı ele geçse bile anahtar okunamaz.
public class McpAnahtari
{
    public int Id { get; set; }

    public string KullaniciId { get; set; } = "";
    public IdentityUser? Kullanici { get; set; }

    public string AnahtarOzeti { get; set; } = "";

    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
}
