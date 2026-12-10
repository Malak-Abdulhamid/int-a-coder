namespace LearningPlatform.ViewModels.Public;

/// <summary>Only visible ("Not Hidden") reviews are rendered on public Course Details.</summary>
public class CourseReviewItemViewModel
{
    public int ReviewId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public int RatingValue { get; set; }
    public string? WrittenReview { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsEdited { get; set; }
}
