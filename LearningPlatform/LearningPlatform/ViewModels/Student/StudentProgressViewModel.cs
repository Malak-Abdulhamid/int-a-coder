namespace LearningPlatform.ViewModels.Student;

public class LessonProgressRowViewModel
{
    public string CourseName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string LessonTitle { get; set; } = string.Empty;
    /// <summary>Completed | In Progress | Didn't Start</summary>
    public string Status { get; set; } = "Didn't Start";
    public DateTime? LastActivityAt { get; set; }
    public int LessonId { get; set; }
}

public class StudentProgressViewModel
{
    public double OverallProgressPercent { get; set; }
    public int CompletedLessons { get; set; }
    public int TotalLessons { get; set; }
    public int CompletedModules { get; set; }
    public List<EnrolledCourseCardViewModel> CourseProgress { get; set; } = new();
    public List<LessonProgressRowViewModel> RecentLessons { get; set; } = new();
}
