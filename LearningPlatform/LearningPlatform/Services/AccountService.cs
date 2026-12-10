using System.Text.RegularExpressions;
using LearningPlatform.Data;
using LearningPlatform.Models.Identity;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Account;
using Microsoft.AspNetCore.Identity;

namespace LearningPlatform.Services;

public class AccountService : IAccountService
{
    private static readonly HashSet<string> AllowedPublicRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Student", "Teacher", "Guardian"
    };

    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public AccountService(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    public async Task<AuthResult> LoginAsync(LoginViewModel model)
    {
        var identifier = model.UsernameOrEmail.Trim();
        var user = await _userManager.FindByEmailAsync(identifier)
            ?? await _userManager.FindByNameAsync(identifier);

        if (user is null)
            return new AuthResult(false, Errors: new[] { "Invalid username/email or password." });

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
            return new AuthResult(false, Errors: new[] { "This account is temporarily locked. Please try again later." });

        if (!result.Succeeded)
            return new AuthResult(false, Errors: new[] { "Invalid username/email or password." });

        var roles = await _userManager.GetRolesAsync(user);
        var area = roles.FirstOrDefault() switch
        {
            "Admin" => "Admin",
            "Teacher" => "Teacher",
            "Student" => "Student",
            "Guardian" => "Guardian",
            "TeachingAssistant" => "TeachingAssistant",
            _ => null
        };

        return new AuthResult(true, RedirectArea: area);
    }

    public async Task<AuthResult> RegisterAsync(RegisterViewModel model)
    {
        var role = model.Role?.Trim() ?? string.Empty;
        if (!AllowedPublicRoles.Contains(role))
            return new AuthResult(false, Errors: new[] { "Public registration is only available for Student, Teacher, and Guardian accounts." });

        // Normalize casing
        var normalizedRole = AllowedPublicRoles.First(r => r.Equals(role, StringComparison.OrdinalIgnoreCase));

        var firstName = NormalizeName(model.FirstName);
        var secondName = NormalizeName(model.SecondName);
        if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(secondName))
            return new AuthResult(false, Errors: new[] { "First name and second name are required." });

        var phone = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
        if (phone is not null && !Regex.IsMatch(phone, @"^\d{11}$"))
            return new AuthResult(false, Errors: new[] { "Phone number must be exactly 11 digits." });

        if (normalizedRole == "Guardian" && phone is null)
            return new AuthResult(false, Errors: new[] { "Phone number is required for Guardian accounts." });

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var user = new IdentityUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                PhoneNumber = phone
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                await tx.RollbackAsync();
                return new AuthResult(false, Errors: createResult.Errors.Select(e => e.Description).ToList());
            }

            var roleResult = await _userManager.AddToRoleAsync(user, normalizedRole);
            if (!roleResult.Succeeded)
            {
                await tx.RollbackAsync();
                return new AuthResult(false, Errors: roleResult.Errors.Select(e => e.Description).ToList());
            }

            switch (normalizedRole)
            {
                case "Student":
                    _db.Students.Add(new Student
                    {
                        UserId = user.Id,
                        FirstName = firstName,
                        SecondName = secondName,
                        Age = model.Age,
                        StudyYear = string.IsNullOrWhiteSpace(model.StudyYear) ? "First Secondary" : model.StudyYear.Trim(),
                        School = string.IsNullOrWhiteSpace(model.School) ? null : model.School.Trim(),
                        PhoneNumber = phone,
                        PhoneVerified = false
                    });
                    break;

                case "Teacher":
                    _db.Teachers.Add(new Teacher
                    {
                        UserId = user.Id,
                        FirstName = firstName,
                        SecondName = secondName,
                        Age = model.Age,
                        ExperienceYear = model.ExperienceYear ?? 0,
                        Degree = string.IsNullOrWhiteSpace(model.Degree) ? null : model.Degree.Trim(),
                        School = string.IsNullOrWhiteSpace(model.School) ? null : model.School.Trim()
                    });
                    break;

                case "Guardian":
                    _db.Guardians.Add(new Guardian
                    {
                        UserId = user.Id,
                        FirstName = firstName,
                        SecondName = secondName,
                        PhoneNumber = phone,
                        PhoneVerified = false
                    });
                    break;
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new AuthResult(true);
        }
        catch
        {
            await tx.RollbackAsync();
            return new AuthResult(false, Errors: new[] { "Could not complete registration right now. Please try again." });
        }
    }

    public Task LogoutAsync() => _signInManager.SignOutAsync();

    public static string NormalizeName(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var stripped = new string(input.Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (stripped.Length == 0) return string.Empty;
        return char.ToUpperInvariant(stripped[0]) + stripped[1..].ToLowerInvariant();
    }
}
