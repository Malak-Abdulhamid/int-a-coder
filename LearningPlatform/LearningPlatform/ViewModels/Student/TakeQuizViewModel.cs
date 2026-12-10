namespace LearningPlatform.ViewModels.Student;

public class QuizQuestionInputViewModel
{
    public int QuestionId { get; set; }
    public int Order { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public string? CodeSnippet { get; set; }
    /// <summary>MCQ | Written</summary>
    public string QuestionType { get; set; } = "MCQ";
    public decimal Marks { get; set; }
    public List<string> Choices { get; set; } = new();
    public string? SelectedAnswer { get; set; }
}

public class TakeQuizViewModel
{
    public int QuizId { get; set; }
    /// <summary>Module | Lesson</summary>
    public string QuizType { get; set; } = "Module";
    public string Title { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public decimal TotalMarks { get; set; }
    public int AttemptNumber { get; set; } = 1;
    public int? MaxAttempts { get; set; }
    public int? ReturnModuleId { get; set; }
    public List<QuizQuestionInputViewModel> Questions { get; set; } = new();
}

public class QuizResultViewModel
{
    public int AttemptId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public string QuizType { get; set; } = "Module";
    public int AttemptNumber { get; set; }
    public decimal? Grade { get; set; }
    public decimal TotalMarks { get; set; }
    public bool HasPendingManualGrading { get; set; }
    public string? Feedback { get; set; }
    public DateTime SubmittedAt { get; set; }
    public int? ReturnModuleId { get; set; }
}
