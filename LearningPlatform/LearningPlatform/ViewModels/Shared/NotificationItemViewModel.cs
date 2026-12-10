namespace LearningPlatform.ViewModels.Shared;

public class NotificationItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public string? TargetUrl { get; set; }
}
