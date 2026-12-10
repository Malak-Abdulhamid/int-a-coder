namespace LearningPlatform.ViewModels.Teacher;

public class TeacherCourseSummaryViewModel
{
    public int CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    public int EnrolledStudents { get; set; }
    public int ModuleCount { get; set; }
    public decimal MinModulePriceEgp { get; set; }
    /// <summary>Approved | Pending | Archived | Rejected</summary>
    public string Status { get; set; } = "Approved";
    public double AvgCompletionPercent { get; set; }
}

public class DailyActivePointViewModel
{
    public string Day { get; set; } = string.Empty;
    public int Count { get; set; }
    public int HeightPercent { get; set; }
}

public class TeacherDashboardViewModel
{
    public string TeacherName { get; set; } = string.Empty;
    public int EnrolledStudentsCount { get; set; }
    public int ActiveThisWeekCount { get; set; }
    public double AverageQuizScorePercent { get; set; }
    public int NeedsGradingCount { get; set; }
    public decimal AvailableBalanceEgp { get; set; }
    public decimal OnHoldBalanceEgp { get; set; }
    public List<DailyActivePointViewModel> WeeklyActivity { get; set; } = new();
    public List<TeacherCourseSummaryViewModel> Courses { get; set; } = new();
}
