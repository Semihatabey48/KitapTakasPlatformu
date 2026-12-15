using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Veritabaný Baðlantýsý (MS SQL)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. ASP.NET Core Identity ve Rol Yapýsý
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

// 3. Dependency Injection Servis Kaydý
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

app.UseAuthentication(); // Kimlik doðrulama
app.UseAuthorization();  // Yetkilendirme

// Admin Area Route Tanýmý
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 4. Baþlangýç Verileri (Admin, Roller, Örnek Bölüm/Ders)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<KitapTakasPlatformu.Data.ApplicationDbContext>();

    var deptName = "Bilgisayar Mühendisliði";
    var department = await context.Departments.FirstOrDefaultAsync(d => d.Name == deptName);
    if (department == null)
    {
        department = new KitapTakasPlatformu.Models.Department { Name = deptName };
        context.Departments.Add(department);
        await context.SaveChangesAsync();
    }

    var bmCourses = new List<string>
    {
        "Að ve Sistem Yönetimi",
        "Ajan Tabanlý Yapay Zeka Sistemleri",
        "Algýlama ve Veri Toplama",
        "Algoritmalar",
        "Almanca II",
        "Atatürk Ýlkeleri ve Ýnkýlap Tarihi",
        "Ayrýk Matematik",
        "Biçimsel Diller ve Otomata",
        "Bilgi Güvenliði ve Kriptografi",
        "Bilgisayar Aðlarý",
        "Bilgisayar Mimarisi ve Organizasyonu",
        "Bilgisayar Mühendisliðinde Proje Uygulamalarý",
        "Bilgisayar Programlama II",
        "Bitirme Tezi I",
        "Bitirme Tezi II",
        "Derin Öðrenmeye Giriþ",
        "Disiplinler Arasý Proje Hazýrlama",
        "Doðal Dil Ýþleme",
        "Endüstri 4.0 ve Dijital Dönüþüm",
        "Etkili ve Baþarýlý Ýletiþim",
        "Fizik II",
        "Gömülü Sistem Programlama",
        "Görüntü Ýþlemeye Giriþ",
        "Ýçerik Yönetim Sistemleri",
        "Ýleri Java Programlama",
        "Ýngilizce I",
        "Ýngilizce Konuþma Becerileri",
        "Kalkülüs II",
        "Makine Öðrenmesi",
        "Mesleki Yabancý Dil II",
        "Mikroservisler",
        "Mühendislik Ekonomisi",
        "Nesnelerin Ýnterneti",
        "Olasýlýk ve Ýstatistik",
        "Python Programlama",
        "Sanal ve Artýrýlmýþ Gerçeklik",
        "Sayýsal Çözümleme",
        "Sayýsal Sistem Tasarýmý",
        "Sýzma Testleri",
        "Temel Elektrik ve Elektronik",
        "Türk Dili",
        "Üretken Yapay Zeka",
        "Veri Yapýlarý",
        "Web Teknolojilerine Giriþ",
        "Yapay Zekada Güncel Uygulamalar",
        "Yazýlým Doðrulama ve Geçerleme",
        "Yazýlým Mühendisliði",
        "Yazýlým Tasarým ve Mimarisi"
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
app.Run();