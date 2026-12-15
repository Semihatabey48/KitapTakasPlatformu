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

            // 2. Varsayılan Admin kullanıcısı oluştur
            string adminEmail = "admin@isubu.edu.tr";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new AppUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Sistem Yöneticisi",
                    StudentNumber = "0000000000",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, "Admin123");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            // 3. Örnek Bölüm ve Ders ekle (Tablo boşsa)
            if (!context.Departments.Any())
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