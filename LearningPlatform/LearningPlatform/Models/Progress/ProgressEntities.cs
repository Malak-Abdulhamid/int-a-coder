using LearningPlatform.Models.Assessments;
using LearningPlatform.Models.Courses;
using LearningPlatform.Models.Identity;

namespace LearningPlatform.Models.Progress;

public class Enrollment
{
    public int EnrollmentId { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public bool AccessStatus { get; set; }
    public string EnrollmentType { get; set; } = string.Empty;
    public int StudentId { get; set; }
    public int CourseId { get; set; }

    public Student Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
}

public class ModuleEnrollment
{
    public int ModuleEnrollmentId { get; set; }
    public int StudentId { get; set; }
    public int ModuleId { get; set; }
    public bool AccessStatus { get; set; }
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

    public Student Student { get; set; } = null!;
    public Module Module { get; set; } = null!;
}

public class LessonProgress
{
    public int ProgressId { get; set; }
    /// <summary>Completed | In Progress | Didn't Start</summary>
    public string Status { get; set; } = "Didn't Start";
    public bool VideoCompleted { get; set; }
    public DateTime LastAccessed { get; set; } = DateTime.UtcNow;
    public int StudentId { get; set; }
    public int LessonId { get; set; }

    public Student Student { get; set; } = null!;
    public Lesson Lesson { get; set; } = null!;
}

public class QuizAttempt
{
    public int AttemptId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }
    public int AttemptNumber { get; set; } = 1;
    public decimal? Grade { get; set; }
    public string? Feedback { get; set; }
    public int StudentId { get; set; }
    public int? QuizModuleId { get; set; }
    public int? QuizLessonId { get; set; }

    public Student Student { get; set; } = null!;
    public QuizModule? QuizModule { get; set; }
    public QuizLesson? QuizLesson { get; set; }
    public ICollection<QuizAttemptAnswer> Answers { get; set; } = new List<QuizAttemptAnswer>();
}

public class QuizAttemptAnswer
{
    public int AnswerId { get; set; }
    public int AttemptId { get; set; }
    public int? McqId { get; set; }
    public int? WrittenQuestionId { get; set; }
    public int? SelectedChoiceId { get; set; }
    public string? WrittenAnswerText { get; set; }
    public decimal? MarksAwarded { get; set; }

    public QuizAttempt Attempt { get; set; } = null!;
    public Mcq? Mcq { get; set; }
    public QuestionWritten? WrittenQuestion { get; set; }
    public Choice? SelectedChoice { get; set; }
}

public class AssignmentSubmission
{
    public int SubmissionId { get; set; }
    public decimal? Grade { get; set; }
    public string Status { get; set; } = "Submitted";
    public string SubmissionContentUrl { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public string? Feedback { get; set; }
    public DateTime? GradedAt { get; set; }
    public int AssignmentId { get; set; }
    public int StudentId { get; set; }

    public Assignment Assignment { get; set; } = null!;
    public Student Student { get; set; } = null!;
}
