namespace LearningPlatform.ViewModels.Admin;

public class AdminModerationReviewItemViewModel
{
    public int ReviewId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public int RatingValue { get; set; }
    public string? WrittenReview { get; set; }
    /// <summary>Not Hidden | Hidden</summary>
    public string Status { get; set; } = "Not Hidden";
    public bool IsEdited { get; set; }
    public bool IsTeacherDisputed { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminReviewModerationViewModel
{
    public string? StatusFilter { get; set; } = "All";
    public List<AdminModerationReviewItemViewModel> Reviews { get; set; } = new();
}
