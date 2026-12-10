using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Teacher;

public class CurriculumLessonItemViewModel
{
    public int LessonId { get; set; }
    public int LessonOrder { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool HasVideo { get; set; }
    public bool HasQuiz { get; set; }
    public int? QuizId { get; set; }
    public bool HasAssignment { get; set; }
    public int? AssignmentId { get; set; }
}

public class CurriculumModuleItemViewModel
{
    public int ModuleId { get; set; }
    public int ModuleOrder { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Progressive | FullyRecorded</summary>
    public string ReleaseType { get; set; } = "Progressive";
    public decimal Price { get; set; }
    public bool HasMandatoryQuiz { get; set; }
    public int? MandatoryQuizId { get; set; }
    public List<CurriculumLessonItemViewModel> Lessons { get; set; } = new();
}

public class AddModuleInputViewModel
{
    public int CourseId { get; set; }

    [Required(ErrorMessage = "Module name is required.")]
    [StringLength(150, ErrorMessage = "Module name must be 150 characters or fewer.")]
    [Display(Name = "Module name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description must be 500 characters or fewer.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Range(1, 500, ErrorMessage = "Module order must be between 1 and 500.")]
    [Display(Name = "Module order")]
    public int ModuleOrder { get; set; } = 1;

    [Required]
    [Display(Name = "Release type")]
    public string ReleaseType { get; set; } = "Progressive";

    [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100,000 EGP.")]
    [Display(Name = "Price (EGP)")]
    public decimal Price { get; set; }
}

public class CourseCurriculumViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public List<CurriculumModuleItemViewModel> Modules { get; set; } = new();
    public AddModuleInputViewModel NewModule { get; set; } = new();
}
