using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Student;

public class AssignmentSubmissionViewModel
{
    public int AssignmentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string? Instructions { get; set; }
    public decimal MaxGrade { get; set; }
    /// <summary>Not Submitted | Submitted | Graded</summary>
    public string Status { get; set; } = "Not Submitted";

    [Required(ErrorMessage = "Enter the link to your assignment submission.")]
    [Url(ErrorMessage = "Enter a valid URL starting with https:// or http://.")]
    [StringLength(2048, ErrorMessage = "URL must be 2048 characters or fewer.")]
    [Display(Name = "Submission URL")]
    public string SubmissionContentUrl { get; set; } = string.Empty;

    public decimal? Grade { get; set; }
    public string? Feedback { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public int? NextLessonId { get; set; }
    public int? ModuleId { get; set; }
}
