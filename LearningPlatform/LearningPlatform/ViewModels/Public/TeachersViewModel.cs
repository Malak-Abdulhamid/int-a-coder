namespace LearningPlatform.ViewModels.Public;

public class TeacherPublishedCourseViewModel
{
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
}

public class TeacherDirectoryItemViewModel
{
    public int TeacherId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public string Title { get; set; } = "Computer Science Educator";
    public string Bio { get; set; } = "Passionate educator on Codex.";
    public string? School { get; set; }
    public int ExperienceYears { get; set; }
    public string? AvatarUrl { get; set; }
    public List<string> Grades { get; set; } = new();
    public int CoursesCount { get; set; }
    public double AverageRating { get; set; }
    public int ReviewsCount { get; set; }
    public string AccentVariant { get; set; } = "mint";
    public List<TeacherPublishedCourseViewModel> PublishedCourses { get; set; } = new();
}

public class TeachersIndexViewModel
{
    public List<TeacherDirectoryItemViewModel> Teachers { get; set; } = new();
    public List<string> AvailableGrades { get; set; } = new();
    public string? SearchQuery { get; set; }
    public string? SelectedGrade { get; set; }
    public int TotalTeachersCount { get; set; }
}
