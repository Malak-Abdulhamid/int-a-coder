namespace LearningPlatform.ViewModels.Public;

public class LessonPreviewViewModel
{
    public int LessonId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int LessonOrder { get; set; }
    public bool HasQuiz { get; set; }
    public bool HasAssignment { get; set; }
}
