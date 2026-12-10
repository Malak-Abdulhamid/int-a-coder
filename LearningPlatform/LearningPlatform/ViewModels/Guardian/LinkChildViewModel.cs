using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Guardian;

public class LinkChildViewModel
{
    [Required(ErrorMessage = "Enter the student's email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(150)]
    [Display(Name = "Student email address")]
    public string StudentEmail { get; set; } = string.Empty;

    [RegularExpression(@"^\d{11}$", ErrorMessage = "Phone number must be exactly 11 digits.")]
    [StringLength(20)]
    [Display(Name = "Student phone number (optional)")]
    public string? StudentPhoneNumber { get; set; }

    public bool GuardianPhoneVerified { get; set; }
    public List<LinkedChildSummaryViewModel> ExistingLinks { get; set; } = new();
}
