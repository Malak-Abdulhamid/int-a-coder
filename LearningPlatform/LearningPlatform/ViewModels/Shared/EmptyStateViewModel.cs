namespace LearningPlatform.ViewModels.Shared;

public class EmptyStateViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ActionText { get; set; }
    public string? ActionUrl { get; set; }
    /// <summary>search | grid | book | bell | inbox</summary>
    public string? IconName { get; set; }
}
