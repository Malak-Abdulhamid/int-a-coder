namespace LearningPlatform.ViewModels.Admin;

public class AdminCourseLifecycleItemViewModel
{
    public int CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    /// <summary>Approved | Pending | Archived | Rejected</summary>
    public string Status { get; set; } = "Approved";
    public DateTime CreatedAt { get; set; }
    public DateTime? LifeCycleStartDate { get; set; }
    public DateTime? LifecycleEndsAt { get; set; }
    public int? DaysRemaining { get; set; }
    public int EnrolledCount { get; set; }
}

public class AdminCoursesLifecycleViewModel
{
    public string? StatusFilter { get; set; } = "All";
    public List<AdminCourseLifecycleItemViewModel> Courses { get; set; } = new();
}
