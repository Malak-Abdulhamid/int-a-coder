using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Student;

public class CourseReviewFormViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    /// <summary>True if the student has completed at least 1 module in this course.</summary>
    public bool IsEligible { get; set; }
    public bool IsEditing { get; set; }

    [Required(ErrorMessage = "Choose a rating from 1 to 5 stars.")]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    [Display(Name = "Rating")]
    public int RatingValue { get; set; } = 5;

    [StringLength(2000, ErrorMessage = "Review must be 2000 characters or fewer.")]
    [Display(Name = "Written review (optional)")]
    public string? WrittenReview { get; set; }
}
