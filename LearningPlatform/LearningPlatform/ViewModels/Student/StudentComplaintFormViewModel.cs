using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Student;

public class SelectOptionViewModel
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class StudentComplaintItemViewModel
{
    public int TicketId { get; set; }
    public string Type { get; set; } = "Tech";
    public string? TargetName { get; set; }
    public string Description { get; set; } = string.Empty;
    /// <summary>In Review | Resolved | Waiting for Teacher Response</summary>
    public string Status { get; set; } = "In Review";
    public DateTime CreatedAt { get; set; }
}

public class StudentComplaintFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Choose a complaint type.")]
    [Display(Name = "Complaint type")]
    public string Type { get; set; } = "Tech"; // Tech | Teacher | TeachingAssistant

    [Display(Name = "Select Teacher")]
    public int? TargetTeacherId { get; set; }

    [Display(Name = "Select Teaching Assistant")]
    public int? TargetAssistantId { get; set; }

    [Required(ErrorMessage = "Describe the issue.")]
    [StringLength(2000, ErrorMessage = "Description must be 2000 characters or fewer.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    public List<SelectOptionViewModel> AvailableTeachers { get; set; } = new();
    public List<SelectOptionViewModel> AvailableAssistants { get; set; } = new();
    public List<StudentComplaintItemViewModel> PreviousComplaints { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type == "Teacher" && !TargetTeacherId.HasValue)
            yield return new ValidationResult("Select the teacher this complaint is about.", new[] { nameof(TargetTeacherId) });

        if (Type == "TeachingAssistant" && !TargetAssistantId.HasValue)
            yield return new ValidationResult("Select the teaching assistant this complaint is about.", new[] { nameof(TargetAssistantId) });
    }
}
