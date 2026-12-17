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
    public DbSet<Randevu> Randevular { get; set; }
    public DbSet<Musaitlik> Musaitlikler { get; set; }
    public DbSet<KlinikBilgisi> KlinikBilgileri { get; set; }
    public DbSet<McpAnahtari> McpAnahtarlari { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity tablolarının ayarları için önce taban sınıf çağrılmalı.
        base.OnModelCreating(modelBuilder);

        // Veteriner <-> Hizmet çoka-çok. Ara tablonun adını biz veriyoruz.
        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        // Hekim hesabı silinirse hekim kaydı kalır, sadece bağlantı boşalır.
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // Randevusu olan hekim veya hizmet silinemesin (Restrict).
        // Varsayılan Cascade olsaydı hizmeti silmek geçmiş randevuları da silerdi.
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Çakışma sorgusu hekim + tarih üzerinden arama yapar, index hızlandırır.
        modelBuilder.Entity<Randevu>()
            .HasIndex(r => new { r.VeterinerId, r.Baslangic });

        // Her kullanıcının en fazla bir MCP anahtarı olur; anahtar özetiyle arama yapılır.
        modelBuilder.Entity<McpAnahtari>().HasIndex(a => a.KullaniciId).IsUnique();
        modelBuilder.Entity<McpAnahtari>().HasIndex(a => a.AnahtarOzeti).IsUnique();

        // Başlangıç verisi (HasData): migration ile birlikte veritabanına yazılır.
        modelBuilder.Entity<KlinikBilgisi>().HasData(new KlinikBilgisi
        {
            Id = 1,
            Ad = "Patiler Veteriner Kliniği",
            Adres = "Kemalpaşa Mah. Üniversite Cad. No: 12, Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        });

        modelBuilder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel Muayene", SureDakika = 30, Ucret = 600, Aciklama = "Genel sağlık kontrolü ve fiziki muayene." },
            new Hizmet { Id = 2, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 450, Aciklama = "Karma, kuduz, iç-dış parazit vb. aşılar." },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 4000, Aciklama = "Kedi ve köpekler için kısırlaştırma operasyonu." },
            new Hizmet { Id = 4, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1800, Aciklama = "Diş taşı temizliği ve ağız kontrolü." },
            new Hizmet { Id = 5, Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 750, Aciklama = "Tüy kesimi, tırnak kesimi ve banyo." });
    }
}
