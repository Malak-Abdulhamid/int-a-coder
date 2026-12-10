using LearningPlatform.Models.Assessments;
using LearningPlatform.Models.Identity;
using LearningPlatform.Models.Operations;
using LearningPlatform.Models.Progress;

namespace LearningPlatform.Models.Courses;

public class Course
{
    public int CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Grade { get; set; } = string.Empty;
    public string? UrlImage { get; set; }
    public byte[]? CoverImageData { get; set; }
    public string? CoverImageContentType { get; set; }
    public string Term { get; set; } = string.Empty;
    /// <summary>Approved | Pending | Archived | Rejected</summary>
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LifeCycleStartDate { get; set; }
    public int TeacherId { get; set; }

    public Teacher Teacher { get; set; } = null!;
    public ICollection<CourseTA> CourseTAs { get; set; } = new List<CourseTA>();
    public ICollection<Module> Modules { get; set; } = new List<Module>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<PaymentTransaction> PaymentTransactions { get; set; } = new List<PaymentTransaction>();
    public ICollection<CourseReview> CourseReviews { get; set; } = new List<CourseReview>();
}

public class CourseTA
{
    public int CourseId { get; set; }
    public int AssistantId { get; set; }

    public Course Course { get; set; } = null!;
    public TeachingAssistant Assistant { get; set; } = null!;
}

public class Module
{
    public int ModuleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ModuleOrder { get; set; }
    /// <summary>Progressive | FullyRecorded</summary>
    public string ReleaseType { get; set; } = "Progressive";
    public decimal Price { get; set; } = 0.00m;
    public int CourseId { get; set; }

    public Course Course { get; set; } = null!;
    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public QuizModule? QuizModule { get; set; }
    public ICollection<ModuleEnrollment> ModuleEnrollments { get; set; } = new List<ModuleEnrollment>();
    public ICollection<PaymentTransaction> PaymentTransactions { get; set; } = new List<PaymentTransaction>();
}

public class Lesson
{
    public int LessonId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? VideoUrl { get; set; }
    public int LessonOrder { get; set; }
    public int ModuleId { get; set; }

    public Module Module { get; set; } = null!;
    public ICollection<QuizLesson> QuizLessons { get; set; } = new List<QuizLesson>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    public ICollection<LessonProgress> LessonProgresses { get; set; } = new List<LessonProgress>();
}
