using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

// Uygulamanın veritabanına açılan kapısı. IdentityDbContext'ten türediği için
// kullanıcı ve rol tabloları da buradan gelir. Her DbSet bir tabloya karşılık gelir.
public class ApplicationDbContext : IdentityDbContext
{
    // Provider (SQLite) ve bağlantı dizesi Program.cs'teki AddDbContext'ten, DI ile gelir.
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Hizmet> Hizmetler { get; set; }
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
    public DbSet<AsiKaydi> AsiKayitlari { get; set; }
}
