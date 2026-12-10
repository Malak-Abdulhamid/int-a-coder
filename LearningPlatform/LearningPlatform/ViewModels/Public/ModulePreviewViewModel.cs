namespace LearningPlatform.ViewModels.Public;

public class ModulePreviewViewModel
{
    public int ModuleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ModuleOrder { get; set; }
    /// <summary>"Progressive" (7-day refund) or "FullyRecorded" (24-hour refund).</summary>
    public string ReleaseType { get; set; } = "Progressive";
    public decimal Price { get; set; }
    public bool HasMandatoryQuiz { get; set; }
    public bool IsEnrolled { get; set; }
    public List<LessonPreviewViewModel> Lessons { get; set; } = new();

    public bool IsFree => Price <= 0;
    public string PriceDisplay => IsFree ? "Free" : $"{Price:N0} EGP";
    public string RefundWindowLabel => string.Equals(ReleaseType, "FullyRecorded", StringComparison.OrdinalIgnoreCase)
        ? "24-hour refund"
        : "7-day refund";
    public string ReleaseTypeLabel => string.Equals(ReleaseType, "FullyRecorded", StringComparison.OrdinalIgnoreCase)
        ? "Fully Recorded"
        : "Progressive";
}
