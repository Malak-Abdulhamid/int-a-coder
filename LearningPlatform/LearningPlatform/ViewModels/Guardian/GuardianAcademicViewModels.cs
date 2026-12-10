using System.ComponentModel.DataAnnotations;
using LearningPlatform.ViewModels.Shared;

namespace LearningPlatform.ViewModels.Guardian;

public class GuardianCourseProgressItemViewModel
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    public double ProgressPercent { get; set; }
    public int CompletedModules { get; set; }
    public int TotalModules { get; set; }
    public DateTime? LastAccessed { get; set; }
}

public class GuardianGradeItemViewModel
{
    public string Title { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    /// <summary>Quiz | Assignment</summary>
    public string AssessmentType { get; set; } = "Quiz";
    public decimal? Grade { get; set; }
    public decimal MaxGrade { get; set; }
    public bool IsPendingManualGrading { get; set; }
    public string? Feedback { get; set; }
    public DateTime Date { get; set; }
}

public class ChildAcademicOverviewViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudyYear { get; set; } = string.Empty;
    public string? School { get; set; }
    public int EnrolledCoursesCount { get; set; }
    public double OverallProgressPercent { get; set; }
    public int CompletedLessonsCount { get; set; }
    public int PendingGradesCount { get; set; }
    public List<GuardianCourseProgressItemViewModel> Courses { get; set; } = new();
    public List<GuardianGradeItemViewModel> RecentGrades { get; set; } = new();
}

public class GuardianCoursesProgressViewModel
{
    public int? SelectedStudentId { get; set; }
    public List<LinkedChildSummaryViewModel> LinkedChildren { get; set; } = new();
    public List<GuardianCourseProgressItemViewModel> Courses { get; set; } = new();
}

public class GuardianGradesViewModel
{
    public int? SelectedStudentId { get; set; }
    /// <summary>All | Quizzes | Assignments</summary>
    public string? AssessmentFilter { get; set; } = "All";
    public List<LinkedChildSummaryViewModel> LinkedChildren { get; set; } = new();
    public List<GuardianGradeItemViewModel> Grades { get; set; } = new();
}

public class GuardianNotificationsViewModel
{
    public int UnreadCount { get; set; }
    public List<NotificationItemViewModel> Notifications { get; set; } = new();
}

public class GuardianProfileViewModel
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Second name is required.")]
    [StringLength(50)]
    [Display(Name = "Second name")]
    public string SecondName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(20)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    public bool PhoneVerified { get; set; }
    public string Email { get; set; } = string.Empty;
}
