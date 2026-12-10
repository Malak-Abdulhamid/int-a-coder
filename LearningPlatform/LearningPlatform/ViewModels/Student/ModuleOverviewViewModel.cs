namespace LearningPlatform.ViewModels.Student;

public class ModuleLessonItemViewModel
{
    public int LessonId { get; set; }
    public int LessonOrder { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public bool IsLocked { get; set; }
    /// <summary>Completed | In Progress | Didn't Start</summary>
    public string Status { get; set; } = "Didn't Start";
    public bool HasQuiz { get; set; }
    public bool HasAssignment { get; set; }
}

public class ModuleOverviewViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public int ModuleId { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ModuleOrder { get; set; }
    public double ModuleProgressPercent { get; set; }
    public List<ModuleLessonItemViewModel> Lessons { get; set; } = new();
    public int MandatoryQuizId { get; set; }
    public string MandatoryQuizTitle { get; set; } = string.Empty;
    public bool IsMandatoryQuizUnlocked { get; set; }
    public List<StudentCourseModuleItemViewModel> CourseModules { get; set; } = new();
}
