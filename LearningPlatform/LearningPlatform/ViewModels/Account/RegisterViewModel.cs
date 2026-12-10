using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Account;

public class RegisterViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Choose an account role.")]
    public string Role { get; set; } = "Student";

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50, ErrorMessage = "First name must be 50 characters or fewer.")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Second name is required.")]
    [StringLength(50, ErrorMessage = "Second name must be 50 characters or fewer.")]
    [Display(Name = "Second name")]
    public string SecondName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm your password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    // Student & Teacher shared optional fields (validated by role below)
    [Display(Name = "Age")]
    public int? Age { get; set; }

    [StringLength(100)]
    [Display(Name = "School")]
    public string? School { get; set; }

    // Student-specific
    [Display(Name = "Study year")]
    public string? StudyYear { get; set; }

    // Teacher-specific
    [Display(Name = "Years of experience")]
    public int? ExperienceYear { get; set; }

    [StringLength(100)]
    [Display(Name = "Degree / qualification")]
    public string? Degree { get; set; }

    // Student (optional) & Guardian (required per UC-24)
    [RegularExpression(@"^\d{11}$", ErrorMessage = "Phone number must be exactly 11 digits.")]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var role = Role?.Trim();
        if (role is not ("Student" or "Teacher" or "Guardian"))
        {
            yield return new ValidationResult("Select Student, Teacher, or Guardian.", new[] { nameof(Role) });
            yield break;
        }

        if (role == "Student" && Age.HasValue && (Age < 10 || Age > 25))
        {
            yield return new ValidationResult("Student age must be between 10 and 25.", new[] { nameof(Age) });
        }

        if (role == "Teacher")
        {
            if (Age.HasValue && Age < 20)
                yield return new ValidationResult("Teacher age must be at least 20.", new[] { nameof(Age) });
            if (ExperienceYear.HasValue && ExperienceYear < 0)
                yield return new ValidationResult("Years of experience cannot be negative.", new[] { nameof(ExperienceYear) });
        }

        if (string.IsNullOrWhiteSpace(FirstName) || !FirstName.Any(c => !char.IsWhiteSpace(c)))
        {
            yield return new ValidationResult("First name is required.", new[] { nameof(FirstName) });
        }

        if (string.IsNullOrWhiteSpace(SecondName) || !SecondName.Any(c => !char.IsWhiteSpace(c)))
        {
            yield return new ValidationResult("Second name is required.", new[] { nameof(SecondName) });
        }

        if (role == "Guardian" && string.IsNullOrWhiteSpace(PhoneNumber))
        {
            yield return new ValidationResult("Phone number is required for Guardian accounts.", new[] { nameof(PhoneNumber) });
        }
    }
}
