using LearningPlatform.Models.Identity;
using LearningPlatform.Models.Platform;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Data;

/// <summary>
/// Idempotent database seeder for roles, default PlatformSetting, and the 2 Admin accounts.
/// </summary>
public static class DbInitializer
{
    public static readonly string[] Roles = { "Admin", "Teacher", "Student", "Guardian", "TeachingAssistant" };

    public static async Task SeedAsync(
    IServiceProvider services,
    IConfiguration configuration)
    {
        var admin1Email = configuration["SeedData:Admin1Email"];
        var admin1Password = configuration["SeedData:Admin1Password"];
        var admin2Email = configuration["SeedData:Admin2Email"];
        var admin2Password = configuration["SeedData:Admin2Password"];
        
        if (string.IsNullOrWhiteSpace(admin1Email) ||
            string.IsNullOrWhiteSpace(admin1Password) ||
            string.IsNullOrWhiteSpace(admin2Email) ||
            string.IsNullOrWhiteSpace(admin2Password))
        {
            throw new InvalidOperationException(
                "Admin seed credentials are missing."
            );
        }
                
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // 1. Seed Roles
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2. Seed Default PlatformSetting
        if (!await db.PlatformSettings.AnyAsync())
        {
            db.PlatformSettings.Add(new PlatformSetting
            {
                TeacherSharePercent = 90,
                ProgressiveHoldDays = 7,
                FullyRecordedHoldHours = 24,
                CourseLifecycleMonths = 12,
                RequireFirstLessonBeforeApproval = true,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        // 3. Seed Exactly 2 Admin Accounts
        var admin1User = await EnsureUserAsync(
                    userManager,
                    configuration["SeedData:Admin1Email"]!,
                    configuration["SeedData:Admin1Password"]!,
                    "Admin"
                );
                
                var admin2User = await EnsureUserAsync(
                    userManager,
                    configuration["SeedData:Admin2Email"]!,
                    configuration["SeedData:Admin2Password"]!,
                    "Admin"
                );

        if (!await db.Admins.AnyAsync(a => a.UserId == admin1User.Id))
        {
            db.Admins.Add(new Admin
            {
                UserId = admin1User.Id,
                FirstName = "Admin",
                SecondName = "One",
                Age = 30
            });
        }

        if (!await db.Admins.AnyAsync(a => a.UserId == admin2User.Id))
        {
            db.Admins.Add(new Admin
            {
                UserId = admin2User.Id,
                FirstName = "Admin",
                SecondName = "Two",
                Age = 32
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task<IdentityUser> EnsureUserAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Failed to seed {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }
}
