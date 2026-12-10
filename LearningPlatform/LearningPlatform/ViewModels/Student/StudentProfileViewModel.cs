using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Student;

public class GuardianLinkItemViewModel
{
    public int GuardianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsVerified { get; set; }
    public DateTime RequestedAt { get; set; }
}

public class StudentProfileViewModel
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Second name is required.")]
    [StringLength(50)]
    [Display(Name = "Second name")]
    public string SecondName { get; set; } = string.Empty;

    [Range(10, 25, ErrorMessage = "Age must be between 10 and 25.")]
    [Display(Name = "Age")]
    public int? Age { get; set; }

    [Required(ErrorMessage = "Study year is required.")]
    [StringLength(50)]
    [Display(Name = "Study year")]
    public string StudyYear { get; set; } = "First Secondary";

    [StringLength(100)]
    [Display(Name = "School")]
    public string? School { get; set; }

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(20)]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    public bool PhoneVerified { get; set; }
    public string Email { get; set; } = string.Empty;

    public List<GuardianLinkItemViewModel> PendingGuardianRequests { get; set; } = new();
    public List<GuardianLinkItemViewModel> LinkedGuardians { get; set; } = new();
}
