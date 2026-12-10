
using LearningPlatform.Models.Identity;
using LearningPlatform.Models.Platform;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LearningPlatform.Data;

/// <summary>
/// Idempotent database seeder for:
/// - Application roles
/// - Default platform settings
/// - Exactly two admin accounts
/// - Admin profiles
/// </summary>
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
        // 1. Read admin credentials from environment variables
        var admin1Email = configuration["SeedData:Admin1Email"];
        var admin1Password = configuration["SeedData:Admin1Password"];

        var admin2Email = configuration["SeedData:Admin2Email"];
        var admin2Password = configuration["SeedData:Admin2Password"];

        // 2. Validate configuration
        if (string.IsNullOrWhiteSpace(admin1Email) ||
            string.IsNullOrWhiteSpace(admin1Password) ||
            string.IsNullOrWhiteSpace(admin2Email) ||
            string.IsNullOrWhiteSpace(admin2Password))
        {
            throw new InvalidOperationException(
                "Admin seed credentials are missing. " +
                "Check SeedData environment variables."
            );
        }

        if (string.Equals(
            admin1Email.Trim(),
            admin2Email.Trim(),
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Admin accounts must have different email addresses."
            );
        }

        // 3. Resolve required services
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

        // 5. Seed all application roles
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole(role)
                );

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to create role '{role}': " +
                        string.Join(
                            "; ",
                            roleResult.Errors.Select(e => e.Description)
                        )
                    );
                }
            }
        }

        // 6. Seed default platform settings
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

        // 7. Ensure first admin account
        var admin1User = await EnsureUserAsync(
            userManager,
            admin1Email.Trim(),
            admin1Password,
            "Admin"
        );

        // 8. Ensure second admin account
        var admin2User = await EnsureUserAsync(
            userManager,
            admin2Email.Trim(),
            admin2Password,
            "Admin"
        );

        // 9. Create first admin profile if missing
        if (!await db.Admins.AnyAsync(
            a => a.UserId == admin1User.Id))
        {
            db.Admins.Add(new Admin
            {
                UserId = admin1User.Id,
                FirstName = "Admin",
                SecondName = "One",
                Age = 30
            });
        }

        // 10. Create second admin profile if missing
        if (!await db.Admins.AnyAsync(
            a => a.UserId == admin2User.Id))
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

    /// <summary>
    /// Creates a user if missing.
    /// If the user already exists without a password,
    /// sets the password using ASP.NET Core Identity.
    /// Also ensures the requested role is assigned.
    /// </summary>
    private static async Task<IdentityUser> EnsureUserAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string password,
        string role)
    {
        // Find existing user
        var user = await userManager.FindByEmailAsync(email);

        // 1. Create user if it does not exist
        if (user is null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(
                user,
                password
            );

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create user '{email}': " +
                    string.Join(
                        "; ",
                        createResult.Errors.Select(e => e.Description)
                    )
                );
            }
        }
        else
        {
            // 2. Ensure email is confirmed
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;

                var updateResult =
                    await userManager.UpdateAsync(user);

                if (!updateResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to confirm email for '{email}': " +
                        string.Join(
                            "; ",
                            updateResult.Errors.Select(e => e.Description)
                        )
                    );
                }
            }

            // 3. Set password only if no password exists
            if (!await userManager.HasPasswordAsync(user))
            {
                var passwordResult =
                    await userManager.AddPasswordAsync(user, password);

                if (!passwordResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to set password for '{email}': " +
                        string.Join(
                            "; ",
                            passwordResult.Errors.Select(e => e.Description)
                        )
                    );
                }
            }
        }

        // 4. Ensure user has the requested role
        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(
                user,
                role
            );

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to assign role '{role}' to '{email}': " +
                    string.Join(
                        "; ",
                        roleResult.Errors.Select(e => e.Description)
                    )
                );
            }
        }

        return user;
    }
}
