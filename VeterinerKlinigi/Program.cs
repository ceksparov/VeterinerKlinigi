using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// SERVİS KAYDI — bu satırlar builder.Build()'dan ÖNCE olmak zorunda.
// ---------------------------------------------------------------

// Veritabanı: SQLite. Bağlantı dizesi appsettings.json'da (parola yok, sadece dosya adı).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity: kullanıcı, rol ve şifre işlemleri. Giriş / kayıt sayfalarını HesapController'da kendimiz yazdık.
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        // E-posta doğrulaması yok; kayıt olan kullanıcı hemen giriş yapabilir.
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;

        // Ödevde istenen admin şifresi "sau" olduğu için şifre kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Giriş çerezi (cookie) ayarları.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimYok";

    // Sayfalarda giriş yapılmamışsa giriş sayfasına yönlendirmek doğru.
    // Ama API ve MCP istemcisi bir HTML sayfası beklemez; onlara 401 / 403 durum kodu dönüyoruz.
    options.Events.OnRedirectToLogin = context =>
    {
        if (ApiIstegiMi(context.Request))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (ApiIstegiMi(context.Request))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// İkinci giriş yöntemi: "Authorization: Bearer <MCP anahtarı>" başlığı (Mcp/McpAnahtarDogrulayici.cs).
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.Sema, null);

// "ApiKullanicisi" kuralı: tarayıcı çereziyle VEYA MCP anahtarıyla giriş yapmış herkes.
// REST API ve MCP ucu bu kuralla korunur.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApiKullanicisi", policy => policy
        .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme, McpAnahtarDogrulayici.Sema)
        .RequireAuthenticatedUser());
});

builder.Services.AddControllersWithViews(options =>
{
    // Model binding'in kendi hata mesajları varsayılan olarak İngilizce ("must be a number" gibi).
    // Kutuya sayı yerine harf yazılınca gösterilen mesajları Türkçeleştiriyoruz.
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalıdır.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    mesajlar.SetValueMustNotBeNullAccessor(alan => $"{alan} boş bırakılamaz.");
    mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
});

// Razor varsayılan olarak yalnızca İngilizce harfleri olduğu gibi yazar; "ş" gibi harfleri
// "&#x15F;" şeklinde kodlar. Tüm Unicode harflerine izin vererek Türkçe metinler sayfa kaynağında
// da okunur kalır. (Güvenlik değişmez: < > " & gibi tehlikeli karakterler yine kodlanır.)
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));

// Servis katmanı: iş kuralları burada. MVC, API ve MCP aynı sınıfları kullanır.
// AddScoped: her request için bir nesne (DbContext de scoped olduğu için uyumlu).
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<AsiServisi>();
builder.Services.AddScoped<RaporServisi>();

// MCP araçları, isteği yapan kullanıcıyı HttpContext üzerinden öğrenir.
builder.Services.AddHttpContextAccessor();

// MCP sunucusu. Stateless: her istek bağımsızdır, oturum (session) tutulmaz.
// Araçlar Mcp/KlinikAraclari.cs dosyasında.
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<KlinikAraclari>();

var app = builder.Build();

// ---------------------------------------------------------------
// UYGULAMA AÇILIRKEN — veritabanı, roller, admin ve örnek veriler.
// ---------------------------------------------------------------
await SeedData.InitializeAsync(app.Services);

// ---------------------------------------------------------------
// MIDDLEWARE HATTI — sıra önemli.
// ---------------------------------------------------------------

// Kültürü tr-TR'ye sabitliyoruz: ücret ve kilo gibi alanlarda "120,50" her makinede
// aynı okunsun (virgül ondalık). Sabitlenmezse kültür işletim sisteminden gelir.
var trTR = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trTR),
    SupportedCultures = [trTR],
    SupportedUICultures = [trTR]
});

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Önce kim olduğun (Authentication), sonra neye yetkin olduğu (Authorization).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id:int?}")
    .WithStaticAssets();

// MCP ucu: http://localhost:5067/mcp — yalnızca giriş yapmış kullanıcılar.
app.MapMcp("/mcp").RequireAuthorization("ApiKullanicisi");

app.Run();

// /api/... ve /mcp adreslerine gelen istekler HTML sayfası değil, veri bekler.
static bool ApiIstegiMi(HttpRequest request)
    => request.Path.StartsWithSegments("/api") || request.Path.StartsWithSegments("/mcp");
