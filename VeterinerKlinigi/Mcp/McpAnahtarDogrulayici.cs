using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Mcp;

// MCP istemcileri (Claude Desktop, MCP Inspector) tarayıcı çerezi taşımaz.
// Bu yüzden her istekte şu başlığı gönderirler:
//     Authorization: Bearer <kullanıcının MCP anahtarı>
// Bu sınıf o başlığı okur, anahtarın özetini veritabanında arar ve bulursa
// isteği o kullanıcı adına (rolleriyle birlikte) giriş yapmış sayar.
// Anahtar yanlışsa ya da yoksa istek 401 Unauthorized ile geri çevrilir.
public class McpAnahtarDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
{
    // Program.cs'te bu ad ile kaydedilir ve [Authorize] tarafından bu adla seçilir.
    public const string Sema = "McpAnahtari";

    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public McpAnahtarDogrulayici(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ApplicationDbContext db,
        UserManager<IdentityUser> userManager)
        : base(options, logger, encoder)
    {
        _db = db;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer "))
            return AuthenticateResult.NoResult(); // başlık yok: bu şema devreye girmez

        var anahtar = baslik["Bearer ".Length..].Trim();
        var ozet = Ozet(anahtar);

        var kayit = await _db.McpAnahtarlari
            .Include(a => a.Kullanici)
            .FirstOrDefaultAsync(a => a.AnahtarOzeti == ozet);
        if (kayit?.Kullanici is null)
            return AuthenticateResult.Fail("MCP anahtarı geçersiz.");

        // Kullanıcının kimliği (Claims): id, e-posta ve rolleri.
        // ErisimUzantilari bu bilgilere bakarak hangi kayıtların görüneceğine karar verir.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kayit.Kullanici.Id),
            new(ClaimTypes.Name, kayit.Kullanici.Email ?? "")
        };
        foreach (var rol in await _userManager.GetRolesAsync(kayit.Kullanici))
            claims.Add(new Claim(ClaimTypes.Role, rol));

        var kimlik = new ClaimsIdentity(claims, Sema);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), Sema));
    }

    // Anahtarın SHA-256 özeti. Aynı anahtar her zaman aynı özeti verir ama özetten anahtar bulunamaz.
    public static string Ozet(string anahtar)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}
