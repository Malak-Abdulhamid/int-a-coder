using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace LearningPlatform.ViewModels.Teacher;

public class TeacherCoursesViewModel
{
    public string StatusFilter { get; set; } = "All"; // All | Approved | Pending | Archived | Rejected
    public List<TeacherCourseSummaryViewModel> Courses { get; set; } = new();
}

public class CourseManageViewModel
{
    public int CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    public string Status { get; set; } = "Approved";
    public int ModuleCount { get; set; }
    public int LessonCount { get; set; }
    public int EnrolledStudents { get; set; }
    public double AverageRating { get; set; }
    public int PendingGradingCount { get; set; }
}

public class CourseBasicsFormViewModel
{
    public int? CourseId { get; set; }

    [Required(ErrorMessage = "Course title is required.")]
    [StringLength(150)]
    [Display(Name = "Course title")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Select a grade.")]
    [StringLength(50)]
    [Display(Name = "Grade")]
    public string Grade { get; set; } = "First Secondary";

    [Required(ErrorMessage = "Select a term.")]
    [StringLength(50)]
    [Display(Name = "Term")]
    public string Term { get; set; } = "Term 1";

    [Url(ErrorMessage = "Enter a valid image URL.")]
    [StringLength(500)]
    [Display(Name = "Cover image URL (optional)")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Upload cover image (optional)")]
    public IFormFile? CoverImageFile { get; set; }

    [Display(Name = "Remove uploaded cover image")]
    public bool RemoveUploadedCoverImage { get; set; }

    public bool HasUploadedCoverImage { get; set; }
    public string? ResolvedCoverImageUrl { get; set; }
}
