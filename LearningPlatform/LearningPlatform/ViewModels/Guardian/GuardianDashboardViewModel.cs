namespace LearningPlatform.ViewModels.Guardian;

public class LinkedChildSummaryViewModel
{
    public int StudentId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string StudyYear { get; set; } = string.Empty;
    public string? School { get; set; }
    public bool IsVerified { get; set; }
    public int EnrolledCoursesCount { get; set; }
    public double OverallProgressPercent { get; set; }
    public double? AverageGradePercent { get; set; }
}

public class GuardianActivityItemViewModel
{
    public string ChildName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
}

public class GuardianDashboardViewModel
{
    public string GuardianName { get; set; } = string.Empty;
    public bool GuardianPhoneVerified { get; set; }
    public List<LinkedChildSummaryViewModel> LinkedChildren { get; set; } = new();
    public List<GuardianActivityItemViewModel> RecentActivity { get; set; } = new();
}
