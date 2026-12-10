namespace LearningPlatform.ViewModels.Shared;

public class StatusBadgeViewModel
{
    public string Label { get; set; } = string.Empty;

    /// <summary>success | warning | danger | info | neutral</summary>
    public string Variant { get; set; } = "neutral";

    public StatusBadgeViewModel() { }

    public StatusBadgeViewModel(string label, string variant)
    {
        Label = label;
        Variant = variant;
    }

    /// <summary>Maps an approved status label (Course, Payment, FeedbackTicket, CourseReview, LessonProgress) to a badge.</summary>
    public static StatusBadgeViewModel From(string status) => new(status, VariantFor(status));

    public static string VariantFor(string status) => status.Trim().ToLowerInvariant() switch
    {
        "approved" or "resolved" or "completed" or "not hidden" => "success",
        "pending" or "in review" or "waiting for teacher response" or "in progress" => "warning",
        "rejected" or "denied" => "danger",
        "archived" or "hidden" or "didn't start" or "didn’t start" => "neutral",
        _ => "info"
    };
}
