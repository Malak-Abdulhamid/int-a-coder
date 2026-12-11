
using LearningPlatform.Models.Identity;
using LearningPlatform.Models.Platform;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LearningPlatform.Data;

public static class DbInitializer
{
    public static readonly string[] Roles =
    {
        "Admin",
        "Teacher",
        "Student",
        "Guardian",
        "TeachingAssistant"
    };

    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        // 1. Read admin credentials
        var admin1Email = configuration["SeedData:Admin1Email"]?.Trim();
        var admin1Password = configuration["SeedData:Admin1Password"];

        var admin2Email = configuration["SeedData:Admin2Email"]?.Trim();
        var admin2Password = configuration["SeedData:Admin2Password"];

        // 2. Validate credentials
        if (string.IsNullOrWhiteSpace(admin1Email) ||
            string.IsNullOrWhiteSpace(admin1Password) ||
            string.IsNullOrWhiteSpace(admin2Email) ||
            string.IsNullOrWhiteSpace(admin2Password))
        {
            throw new InvalidOperationException(
                "Admin seed credentials are missing."
            );
        }

        if (string.Equals(
            admin1Email,
            admin2Email,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Admin emails must be different."
            );
        }

        // 3. Resolve services
        var db = services.GetRequiredService<ApplicationDbContext>();

        var roleManager =
            services.GetRequiredService<RoleManager<IdentityRole>>();

        var userManager =
            services.GetRequiredService<UserManager<IdentityUser>>();

        // 4. Check database connection
        if (!await db.Database.CanConnectAsync())
        {
            throw new InvalidOperationException(
                "Cannot connect to the configured database."
            );
        }

        // 5. Create all roles
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role)
                );

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to create role {role}: " +
                        string.Join("; ",
                            result.Errors.Select(e => e.Description))
                    );
                }
            }
        }

        // 6. Create default platform settings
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

        // 7. Create or repair Admin 1
        var admin1 = await EnsureAdminAsync(
            userManager,
            admin1Email,
            admin1Password
        );

        // 8. Create or repair Admin 2
        var admin2 = await EnsureAdminAsync(
            userManager,
            admin2Email,
            admin2Password
        );

        // 9. Create Admin 1 profile
        if (!await db.Admins.AnyAsync(a => a.UserId == admin1.Id))
        {
            db.Admins.Add(new Admin
            {
                UserId = admin1.Id,
                FirstName = "Admin",
                SecondName = "One",
                Age = 30
            });
        }

        // 10. Create Admin 2 profile
        if (!await db.Admins.AnyAsync(a => a.UserId == admin2.Id))
        {
            db.Admins.Add(new Admin
            {
                UserId = admin2.Id,
                FirstName = "Admin",
                SecondName = "Two",
                Age = 32
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task<IdentityUser> EnsureAdminAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string password)
    {
        // Find existing user
        var user = await userManager.FindByEmailAsync(email);

        // Create user if missing
        if (user == null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user);

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create {email}: " +
                    string.Join("; ",
                        createResult.Errors.Select(e => e.Description))
                );
            }
        }

        // Confirm email
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;

            var updateResult = await userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to confirm email for {email}: " +
                    string.Join("; ",
                        updateResult.Errors.Select(e => e.Description))
                );
            }
        }

        // Generate a password reset token
        var token = await userManager.GeneratePasswordResetTokenAsync(user);

        // Set a fresh password using ASP.NET Identity
        var passwordResult = await userManager.ResetPasswordAsync(
            user,
            token,
            password
        );

        if (!passwordResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to set password for {email}: " +
                string.Join("; ",
                    passwordResult.Errors.Select(e => e.Description))
            );
        }

        // Ensure Admin role
        if (!await userManager.IsInRoleAsync(user, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(
                user,
                "Admin"
            );

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to assign Admin role to {email}: " +
                    string.Join("; ",
                        roleResult.Errors.Select(e => e.Description))
                );
            }
        }

        return user;
    }
}
