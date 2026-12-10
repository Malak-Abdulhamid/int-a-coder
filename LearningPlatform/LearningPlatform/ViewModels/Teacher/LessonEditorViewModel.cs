using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Teacher;

public class LessonEditorViewModel
{
    public int? LessonId { get; set; }
    public int ModuleId { get; set; }
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lesson title is required.")]
    [StringLength(150)]
    [Display(Name = "Lesson title")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Lesson notes & description")]
    public string? Description { get; set; }

    [Range(1, 500, ErrorMessage = "Lesson order must be between 1 and 500.")]
    [Display(Name = "Lesson order")]
    public int LessonOrder { get; set; } = 1;

    [Url(ErrorMessage = "Enter a valid YouTube URL.")]
    [StringLength(500)]
    [Display(Name = "YouTube video URL")]
    public string? VideoUrl { get; set; }

    public string? PreviewYouTubeVideoId { get; set; }
}
