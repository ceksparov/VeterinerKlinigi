using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Data;

// Uygulama ilk açıldığında veritabanını oluşturur, rolleri ve admin hesabını ekler.
public static class SeedData
{
    public const string RolAdmin = "Admin";
    public const string RolVeteriner = "Veteriner";
    public const string RolUye = "Uye";

    private const string AdminEmail = "b211210048@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        // Bekleyen migration'ları uygular; veritabanı dosyası yoksa oluşturur.
        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { RolAdmin, RolVeteriner, RolUye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        var userManager = provider.GetRequiredService<UserManager<IdentityUser>>();
        if (await userManager.FindByEmailAsync(AdminEmail) is null)
        {
            var admin = new IdentityUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true
            };
            var sonuc = await userManager.CreateAsync(admin, AdminSifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException("Admin oluşturulamadı: " +
                    string.Join(", ", sonuc.Errors.Select(e => e.Description)));

            await userManager.AddToRoleAsync(admin, RolAdmin);
        }
    }
}
