using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Admin;

public class PaidCourseApprovalItemViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    public decimal MinModulePriceEgp { get; set; }
    public bool HasFirstLessonPrepared { get; set; }
    public bool TeacherAcknowledgementAccepted { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime SubmittedAt { get; set; }
}

public class PaidCourseApprovalQueueViewModel
{
    public List<PaidCourseApprovalItemViewModel> Courses { get; set; } = new();
}

public class AdminModulePricingItemViewModel
{
    public int ModuleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ReleaseType { get; set; } = "Progressive"; // Progressive | FullyRecorded
    public decimal PriceEgp { get; set; }
    public int LessonCount { get; set; }
    public bool HasMandatoryQuiz { get; set; }
}

public class CourseApprovalReviewViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public bool HasFirstLessonPrepared { get; set; }
    public bool AllModulesHaveMandatoryQuiz { get; set; }
    public bool TeacherAcknowledgementAccepted { get; set; }
    public List<AdminModulePricingItemViewModel> Modules { get; set; } = new();
}

public class CourseRejectionViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select or enter a primary rejection reason.")]
    [StringLength(100)]
    [Display(Name = "Primary reason")]
    public string PrimaryReason { get; set; } = string.Empty;

    [Required(ErrorMessage = "Provide detailed revision notes for the teacher.")]
    [StringLength(2000)]
    [Display(Name = "Detailed feedback & revision notes")]
    public string DetailedFeedback { get; set; } = string.Empty;
}
