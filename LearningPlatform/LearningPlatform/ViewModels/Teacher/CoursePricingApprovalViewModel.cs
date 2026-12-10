using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Teacher;

public class ModulePricingItemViewModel
{
    public int ModuleId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Progressive (7-day hold) | FullyRecorded (24-hour hold)</summary>
    public string ReleaseType { get; set; } = "Progressive";

    [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100,000 EGP.")]
    public decimal Price { get; set; }
}

public class CoursePricingApprovalViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public bool HasFirstLessonPrepared { get; set; }
    public bool AllModulesHaveMandatoryQuiz { get; set; }

    [Display(Name = "I confirm I own or have rights to this content and understand the 7-day / 24-hour refund hold policies.")]
    public bool AcknowledgementAccepted { get; set; }

    public List<ModulePricingItemViewModel> Modules { get; set; } = new();
}
