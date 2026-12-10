using Microsoft.AspNetCore.Identity;

namespace LearningPlatform.Models.Identity;

public class Admin
{
    public int AdminId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string SecondName { get; set; } = string.Empty;
    public int? Age { get; set; }
    public DateOnly DateJoined { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    public IdentityUser User { get; set; } = null!;
    public ICollection<Operations.RefundRequest> ReviewedRefundRequests { get; set; } = new List<Operations.RefundRequest>();
    public ICollection<Operations.FeedbackTicket> ResolvedTickets { get; set; } = new List<Operations.FeedbackTicket>();
}

public class Guardian
{
    public int GuardianId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string SecondName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool PhoneVerified { get; set; }

    public IdentityUser User { get; set; } = null!;
    public ICollection<Monitorship> Monitorships { get; set; } = new List<Monitorship>();
}

public class Student
{
    public int StudentId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string SecondName { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string StudyYear { get; set; } = string.Empty;
    public string? School { get; set; }
    public string? PhoneNumber { get; set; }
    public bool PhoneVerified { get; set; }

    public IdentityUser User { get; set; } = null!;
    public ICollection<Monitorship> Monitorships { get; set; } = new List<Monitorship>();
    public ICollection<Progress.Enrollment> Enrollments { get; set; } = new List<Progress.Enrollment>();
    public ICollection<Progress.ModuleEnrollment> ModuleEnrollments { get; set; } = new List<Progress.ModuleEnrollment>();
    public ICollection<Progress.LessonProgress> LessonProgresses { get; set; } = new List<Progress.LessonProgress>();
    public ICollection<Progress.QuizAttempt> QuizAttempts { get; set; } = new List<Progress.QuizAttempt>();
    public ICollection<Progress.AssignmentSubmission> AssignmentSubmissions { get; set; } = new List<Progress.AssignmentSubmission>();
    public ICollection<Operations.PaymentTransaction> PaymentTransactions { get; set; } = new List<Operations.PaymentTransaction>();
    public ICollection<Operations.RefundRequest> RefundRequests { get; set; } = new List<Operations.RefundRequest>();
    public ICollection<Operations.CourseReview> CourseReviews { get; set; } = new List<Operations.CourseReview>();
    public ICollection<Operations.FeedbackTicket> SubmittedTickets { get; set; } = new List<Operations.FeedbackTicket>();
}

public class Monitorship
{
    public int GuardianId { get; set; }
    public int StudentId { get; set; }
    public bool IsVerified { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guardian Guardian { get; set; } = null!;
    public Student Student { get; set; } = null!;
}

public class Teacher
{
    public int TeacherId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string SecondName { get; set; } = string.Empty;
    public int? Age { get; set; }
    public int? ExperienceYear { get; set; } = 0;
    public string? Degree { get; set; }
    public string? School { get; set; }
    public byte[]? ProfilePictureData { get; set; }
    public string? ProfilePictureContentType { get; set; }

    public IdentityUser User { get; set; } = null!;
    public ICollection<Courses.Course> Courses { get; set; } = new List<Courses.Course>();
    public ICollection<Operations.PaymentTransaction> PaymentTransactions { get; set; } = new List<Operations.PaymentTransaction>();
    public ICollection<Operations.FeedbackTicket> SubmittedTickets { get; set; } = new List<Operations.FeedbackTicket>();
    public ICollection<Operations.FeedbackTicket> TargetedTickets { get; set; } = new List<Operations.FeedbackTicket>();
}

public class TeachingAssistant
{
    public int AssistantId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string SecondName { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string? Degree { get; set; }

    public IdentityUser User { get; set; } = null!;
    public ICollection<Courses.CourseTA> CourseTAs { get; set; } = new List<Courses.CourseTA>();
    public ICollection<Operations.FeedbackTicket> TargetedTickets { get; set; } = new List<Operations.FeedbackTicket>();
}
