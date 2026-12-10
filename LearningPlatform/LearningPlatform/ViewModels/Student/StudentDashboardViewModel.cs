namespace LearningPlatform.ViewModels.Student;

public class StudentCourseModuleItemViewModel
{
    public int ModuleId { get; set; }
    public int ModuleOrder { get; set; }
    public string Name { get; set; } = string.Empty;
    public int LessonCount { get; set; }
    public decimal Price { get; set; }
    public bool IsEnrolled { get; set; }
}

public class EnrolledCourseCardViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string LanguageTag { get; set; } = "</>";
    public string BannerTone { get; set; } = "mint";
    public int CompletedLessons { get; set; }
    public int TotalLessons { get; set; }
    public double ProgressPercent { get; set; }
    public string Status { get; set; } = "In Progress"; // In Progress | Completed
    public int ContinueModuleId { get; set; }
    public int? ContinueLessonId { get; set; }
    public bool CanReview { get; set; }
    public List<StudentCourseModuleItemViewModel> Modules { get; set; } = new();
}

public class UpcomingAssessmentViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string Kind { get; set; } = "Module Quiz"; // Module Quiz | Lesson Quiz | Assignment
    public string ActionUrl { get; set; } = "#";
    public string DueLabel { get; set; } = "Ready anytime";
}

public class StudentDashboardViewModel
{
    public string StudentName { get; set; } = string.Empty;
    public int EnrolledCoursesCount { get; set; }
    public int CompletedLessonsCount { get; set; }
    public double OverallProgressPercent { get; set; }
    public int PendingAssignmentsCount { get; set; }
    public List<EnrolledCourseCardViewModel> ContinueLearning { get; set; } = new();
    public List<UpcomingAssessmentViewModel> UpcomingAssessments { get; set; } = new();
}
