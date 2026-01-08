namespace EMS.Infrastructure.Data;

using EMS.Core.Entities;
using EMS.Infrastructure.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        await db.Database.MigrateAsync();

        string[] roles = ["Admin", "HR", "Employee"];
        foreach (var r in roles)
        {
            if (!await roleManager.RoleExistsAsync(r))
                await roleManager.CreateAsync(new IdentityRole(r));
        }

        // Seed some master data
        if (!await db.Departments.AnyAsync())
        {
            db.Departments.AddRange(
                new Department { Name = "Human Resources", Description = "HR Department" },
                new Department { Name = "Engineering", Description = "Development & IT" },
                new Department { Name = "Finance", Description = "Accounts & Finance" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Positions.AnyAsync())
        {
            db.Positions.AddRange(
                new Position { Title = "HR Executive" },
                new Position { Title = "Software Engineer" },
                new Position { Title = "Accountant" }
            );
            await db.SaveChangesAsync();
        }

        // Seed Admin user
        var adminEmail = "admin@ems.local";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(admin, "Admin@123");
            if (created.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }

        // Seed an HR user
        var hrEmail = "hr@ems.local";
        var hr = await userManager.FindByEmailAsync(hrEmail);
        if (hr == null)
        {
            hr = new ApplicationUser
            {
                UserName = hrEmail,
                Email = hrEmail,
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(hr, "Hr@12345");
            if (created.Succeeded)
            {
                await userManager.AddToRoleAsync(hr, "HR");
            }
        }
    }
}
