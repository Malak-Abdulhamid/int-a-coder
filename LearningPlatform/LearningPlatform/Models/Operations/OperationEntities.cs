using LearningPlatform.Models.Courses;
using LearningPlatform.Models.Identity;

namespace LearningPlatform.Models.Operations;

public class PaymentTransaction
{
    public int PaymentId { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Approved | Pending | Denied</summary>
    public string Status { get; set; } = "Pending";
    public string? ProviderReference { get; set; }
    public DateTime? HoldExpires { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public int ModuleId { get; set; }
    public int TeacherId { get; set; }

    public Student Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public Module Module { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
    public ICollection<RefundRequest> RefundRequests { get; set; } = new List<RefundRequest>();
}

public class RefundRequest
{
    public int RefundRequestId { get; set; }
    public int PaymentId { get; set; }
    public int StudentId { get; set; }
    public int? ReviewedByAdminId { get; set; }
    public string Reason { get; set; } = string.Empty;
    /// <summary>Pending | Approved | Rejected</summary>
    public string Status { get; set; } = "Pending";
    public string? AdminNote { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    public PaymentTransaction Payment { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public Admin? ReviewedByAdmin { get; set; }
}

public class CourseReview
{
    public int ReviewId { get; set; }
    public int RatingValue { get; set; }
    public string? WrittenReview { get; set; }
    /// <summary>Hidden | Not Hidden</summary>
    public string Status { get; set; } = "Not Hidden";
    public bool IsEdited { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }

    public Student Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
}

public class FeedbackTicket
{
    public int TicketId { get; set; }
    public string TargetRole { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    /// <summary>In Review | Resolved | Waiting for Teacher Response</summary>
    public string Status { get; set; } = "In Review";
    public string? ResolutionNotes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? SubmitterStudentId { get; set; }
    public int? SubmitterTeacherId { get; set; }
    public int? TargetTeacherId { get; set; }
    public int? TargetAssistantId { get; set; }
    public int? ResolvedByAdminId { get; set; }

    public Student? SubmitterStudent { get; set; }
    public Teacher? SubmitterTeacher { get; set; }
    public Teacher? TargetTeacher { get; set; }
    public TeachingAssistant? TargetAssistant { get; set; }
    public Admin? ResolvedByAdmin { get; set; }
}
