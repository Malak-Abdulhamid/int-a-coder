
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
                "Admin seed credentials are missing."
            );
        }

        admin1Email = admin1Email.Trim();
        admin2Email = admin2Email.Trim();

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

        // 4. Verify database connection
        if (!await db.Database.CanConnectAsync())
        {
            throw new InvalidOperationException(
                "Cannot connect to the configured database."
            );
        }

        // 5. Create roles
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

        // 7. Ensure Admin 1
        var admin1 = await EnsureUserAsync(
            userManager,
            admin1Email,
            admin1Password,
            "Admin"
        );

        // 8. Ensure Admin 2
        var admin2 = await EnsureUserAsync(
            userManager,
            admin2Email,
            admin2Password,
            "Admin"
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

    private static async Task<IdentityUser> EnsureUserAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        // 1. Create user if missing
        if (user == null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult =
                await userManager.CreateAsync(user, password);

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create {email}: " +
                    string.Join("; ",
                        createResult.Errors.Select(e => e.Description))
                );
            }
        }
        else
        {
            // 2. Confirm email if necessary
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;

                var updateResult =
                    await userManager.UpdateAsync(user);

                if (!updateResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to confirm email for {email}: " +
                        string.Join("; ",
                            updateResult.Errors.Select(e => e.Description))
                    );
                }
            }

            // 3. Add password if missing
            if (!await userManager.HasPasswordAsync(user))
            {
                await AddPasswordAsync(
                    userManager,
                    user,
                    password,
                    email
                );
            }
            else
            {
                // 4. Detect corrupted password hash
                try
                {
                    await userManager.CheckPasswordAsync(user, password);
                }
                catch (FormatException)
                {
                    // Remove corrupted hash
                    var removeResult =
                        await userManager.RemovePasswordAsync(user);

                    if (!removeResult.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Failed to remove corrupted password for {email}: " +
                            string.Join("; ",
                                removeResult.Errors.Select(e => e.Description))
                        );
                    }

                    // Generate a valid Identity password hash
                    await AddPasswordAsync(
                        userManager,
                        user,
                        password,
                        email
                    );
                }
            }
        }

        // 5. Assign role
        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult =
                await userManager.AddToRoleAsync(user, role);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to assign {role} to {email}: " +
                    string.Join("; ",
                        roleResult.Errors.Select(e => e.Description))
                );
            }
        }

        return user;
    }

    private static async Task AddPasswordAsync(
        UserManager<IdentityUser> userManager,
        IdentityUser user,
        string password,
        string email)
    {
        var result = await userManager.AddPasswordAsync(
            user,
            password
        );

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to set password for {email}: " +
                string.Join("; ",
                    result.Errors.Select(e => e.Description))
            );
        }
    }
}
