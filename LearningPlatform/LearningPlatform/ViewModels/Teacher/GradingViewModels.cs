using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Teacher;

public class AssignmentSubmissionQueueItemViewModel
{
    public int SubmissionId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string AssignmentTitle { get; set; } = string.Empty;
    public string Status { get; set; } = "Submitted"; // Submitted | Graded
    public decimal? Grade { get; set; }
    public decimal MaxGrade { get; set; }
    public DateTime SubmittedAt { get; set; }
}

public class QuizSubmissionQueueItemViewModel
{
    public int AttemptId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string QuizTitle { get; set; } = string.Empty;
    public string QuizType { get; set; } = "Module"; // Module | Lesson
    public DateTime SubmittedAt { get; set; }
    public string Status { get; set; } = "Submitted"; // Submitted | Graded
    public string ScoreDisplay { get; set; } = "—";
    public int PendingWrittenCount { get; set; }
}

public class AssignmentSubmissionsQueueViewModel
{
    public string StatusFilter { get; set; } = "All"; // All | Submitted | Graded
    public int? FirstPendingQuizAttemptId { get; set; }
    public List<AssignmentSubmissionQueueItemViewModel> Submissions { get; set; } = new();
    public List<QuizSubmissionQueueItemViewModel> QuizSubmissions { get; set; } = new();
}

public class GradeAssignmentViewModel
{
    public int SubmissionId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string AssignmentTitle { get; set; } = string.Empty;
    public string SubmissionContentUrl { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public decimal MaxGrade { get; set; }

    [Required(ErrorMessage = "Enter a grade.")]
    [Range(0, 1000, ErrorMessage = "Grade must be between 0 and 1000.")]
    public decimal Grade { get; set; }

    [StringLength(2000)]
    public string? Feedback { get; set; }
}

public class WrittenAnswerGradeItemViewModel
{
    public int AnswerId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string StudentAnswerText { get; set; } = string.Empty;
    public decimal MaxMarks { get; set; }
    [Range(0, 1000)]
    public decimal MarksAwarded { get; set; }
}

public class ManualQuizGradingViewModel
{
    public int AttemptId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string QuizTitle { get; set; } = string.Empty;
    public string QuizType { get; set; } = "Module";
    public decimal AutoGradedMcqScore { get; set; }
    public decimal TotalMarks { get; set; }
    public List<WrittenAnswerGradeItemViewModel> WrittenAnswers { get; set; } = new();
    [StringLength(2000)]
    public string? Feedback { get; set; }
}
