using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Teacher;

public class QuizBuilderChoiceViewModel
{
    public string? Text { get; set; }
    public bool IsCorrect { get; set; }
}

public class QuizBuilderQuestionViewModel
{
    public int? QuestionId { get; set; }
    public string? Prompt { get; set; }
    /// <summary>MCQ | Written</summary>
    public string QuestionType { get; set; } = "MCQ";
    public decimal Marks { get; set; } = 2;
    public List<QuizBuilderChoiceViewModel> Choices { get; set; } = new();
}

public class QuizBuilderViewModel
{
    public int? QuizId { get; set; }
    /// <summary>Module | Lesson</summary>
    public string QuizType { get; set; } = "Module";
    public int ParentId { get; set; }
    public int CourseId { get; set; }

    [Required(ErrorMessage = "Quiz title is required.")]
    [StringLength(150)]
    [Display(Name = "Quiz title")]
    public string Title { get; set; } = string.Empty;

    [Range(1, 1000, ErrorMessage = "Total marks must be between 1 and 1000.")]
    [Display(Name = "Total marks")]
    public decimal TotalMarks { get; set; } = 10;

    [Range(1, 100, ErrorMessage = "Max attempts must be between 1 and 100.")]
    [Display(Name = "Max attempts (leave empty for unlimited)")]
    public int? MaxAttempts { get; set; }

    public List<QuizBuilderQuestionViewModel> Questions { get; set; } = new();
}

public class AssignmentEditorViewModel
{
    public int? AssignmentId { get; set; }
    public int LessonId { get; set; }
    public int CourseId { get; set; }

    [Required(ErrorMessage = "Assignment title is required.")]
    [StringLength(150)]
    [Display(Name = "Assignment title")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Instructions")]
    public string? Instructions { get; set; }

    [Range(1, 1000, ErrorMessage = "Max grade must be between 1 and 1000.")]
    [Display(Name = "Max grade")]
    public decimal MaxGrade { get; set; } = 20;
}
