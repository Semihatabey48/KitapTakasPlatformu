using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Veritabanı Bağlantısı (MS SQL)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. ASP.NET Core Identity ve Rol Yapısı
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// 3. Dependency Injection Servis Kaydı
builder.Services.AddScoped<IListingService, ListingService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication(); // Kimlik doğrulama
app.UseAuthorization();  // Yetkilendirme

// Admin Area Route Tanımı
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 4. Otomatik Migration ve Başlangıç Verileri (Admin, Roller, Örnek Bölüm/Ders)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        db.Database.Migrate();

        await DbInitializer.SeedAsync(services);

        var context = db;

    var deptName = "Bilgisayar Mühendisliği";
    var department = await context.Departments.FirstOrDefaultAsync(d => d.Name == deptName);
    if (department == null)
    {
        department = new KitapTakasPlatformu.Models.Department { Name = deptName };
        context.Departments.Add(department);
        await context.SaveChangesAsync();
    }

    var bmCourses = new List<string>
    {
        "Ağ ve Sistem Yönetimi",
        "Ajan Tabanlı Yapay Zeka Sistemleri",
        "Algılama ve Veri Toplama",
        "Algoritmalar",
        "Almanca II",
        "Atatürk İlkeleri ve İnkılap Tarihi",
        "Ayrık Matematik",
        "Biçimsel Diller ve Otomata",
        "Bilgi Güvenliği ve Kriptografi",
        "Bilgisayar Ağları",
        "Bilgisayar Mimarisi ve Organizasyonu",
        "Bilgisayar Mühendisliğinde Proje Uygulamaları",
        "Bilgisayar Programlama II",
        "Bitirme Tezi I",
        "Bitirme Tezi II",
        "Derin Öğrenmeye Giriş",
        "Disiplinler Arası Proje Hazırlama",
        "Doğal Dil İşleme",
        "Endüstri 4.0 ve Dijital Dönüşüm",
        "Etkili ve Başarılı İletişim",
        "Fizik II",
        "Gömülü Sistem Programlama",
        "Görüntü İşlemeye Giriş",
        "İçerik Yönetim Sistemleri",
        "İleri Java Programlama",
        "İngilizce I",
        "İngilizce Konuşma Becerileri",
        "Kalkülüs II",
        "Makine Öğrenmesi",
        "Mesleki Yabancı Dil II",
        "Mikroservisler",
        "Mühendislik Ekonomisi",
        "Nesnelerin İnterneti",
        "Olasılık ve İstatistik",
        "Python Programlama",
        "Sanal ve Artırılmış Gerçeklik",
        "Sayısal Çözümleme",
        "Sayısal Sistem Tasarımı",
        "Sızma Testleri",
        "Temel Elektrik ve Elektronik",
        "Türk Dili",
        "Üretken Yapay Zeka",
        "Veri Yapıları",
        "Web Teknolojilerine Giriş",
        "Yapay Zekada Güncel Uygulamalar",
        "Yazılım Doğrulama ve Geçerleme",
        "Yazılım Mühendisliği",
        "Yazılım Tasarım ve Mimarisi"
    };

    int codeIndex = 101;
    foreach (var courseName in bmCourses)
    {
        bool exists = await context.Courses.AnyAsync(c => c.Name == courseName && c.DepartmentId == department.Id);
        if (!exists)
        {
            context.Courses.Add(new KitapTakasPlatformu.Models.Course
            {
                Code = $"BM{codeIndex++}",
                Name = courseName,
                DepartmentId = department.Id
            });
        }
    }

        await context.SaveChangesAsync();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Veritabanı migration veya başlangıç verileri yüklenirken bir hata oluştu.");
    }
}
app.Run();