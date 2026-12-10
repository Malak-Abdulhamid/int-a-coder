namespace LearningPlatform.ViewModels.Shared;

public class AlertBannerViewModel
{
    /// <summary>success | error | warning | info</summary>
    public string Type { get; set; } = "info";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool Dismissible { get; set; } = true;
}
