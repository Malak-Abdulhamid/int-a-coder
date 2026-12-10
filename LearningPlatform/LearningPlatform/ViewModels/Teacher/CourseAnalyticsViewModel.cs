namespace LearningPlatform.ViewModels.Teacher;

public class ModuleCompletionStatViewModel
{
    public string ModuleName { get; set; } = string.Empty;
    public double CompletionPercent { get; set; }
    public double AvgQuizScorePercent { get; set; }
}

public class CourseAnalyticsViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public int TotalEnrolled { get; set; }
    public double CompletionRatePercent { get; set; }
    public double AvgQuizScorePercent { get; set; }
    public double AverageRating { get; set; }
    public List<ModuleCompletionStatViewModel> Modules { get; set; } = new();
}
