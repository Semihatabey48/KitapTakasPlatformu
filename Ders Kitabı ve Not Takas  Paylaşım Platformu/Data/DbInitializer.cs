using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Identity;

namespace KitapTakasPlatformu.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Rolleri oluştur
            string[] roles = { "Admin", "User" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // 2. Admin kullanıcısı
            // Canlıda şifre appsettings.Secrets.json içindeki Admin:Password'dan gelir; koddaki şifre yalnızca yereldedir
            const string developmentPassword = "Admin123";
            var isDevelopment = serviceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment();
            var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
            var configuredPassword = serviceProvider.GetRequiredService<IConfiguration>()["Admin:Password"];
            if (string.IsNullOrWhiteSpace(configuredPassword) || configuredPassword == developmentPassword)
                configuredPassword = null;

            string adminEmail = "admin@isubu.edu.tr";
            var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
            var newPassword = configuredPassword ?? (isDevelopment ? developmentPassword : null);

            if (existingAdmin == null && newPassword == null)
            {
                logger.LogWarning("Admin hesabı oluşturulmadı: appsettings.Secrets.json içine Admin:Password ekleyin.");
            }
            else if (existingAdmin == null)
            {
                var admin = new AppUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Sistem Yöneticisi",
                    StudentNumber = "0000000000",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, newPassword!);
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
                else
                    logger.LogError("Admin hesabı oluşturulamadı: {Errors}", string.Join(" ", result.Errors.Select(e => e.Description)));
            }
            else if (!isDevelopment && await userManager.CheckPasswordAsync(existingAdmin, developmentPassword))
            {
                // Eski sürümün canlıda bıraktığı, kodda herkesin görebildiği şifreyi değiştir
                if (configuredPassword == null)
                {
                    logger.LogError("GÜVENLİK: Admin hesabı hâlâ koddaki şifreyi kullanıyor. appsettings.Secrets.json içine Admin:Password ekleyin.");
                }
                else
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(existingAdmin);
                    var result = await userManager.ResetPasswordAsync(existingAdmin, token, configuredPassword);
                    if (!result.Succeeded)
                        logger.LogError("Admin şifresi değiştirilemedi: {Errors}", string.Join(" ", result.Errors.Select(e => e.Description)));
                }
            }

            // 3. Örnek Bölüm ve Ders ekle (Tablo boşsa)
            if (!context.Departments.Any() && !context.Courses.Any())
            {
                var dept1 = new Department { Name = "Bilgisayar Mühendisliği" };
                var dept2 = new Department { Name = "Elektrik-Elektronik Mühendisliği" };
                context.Departments.AddRange(dept1, dept2);
                await context.SaveChangesAsync();

                context.Courses.AddRange(
                    new Course { Code = "BLG-305", Name = "Web Teknolojileri ve Programlama", DepartmentId = dept1.Id },
                    new Course { Code = "BLG-201", Name = "Veri Yapıları ve Algoritmalar", DepartmentId = dept1.Id },
                    new Course { Code = "EEM-204", Name = "Devre Analizi", DepartmentId = dept2.Id }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}