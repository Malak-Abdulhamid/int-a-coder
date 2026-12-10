using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using LearningPlatform.ViewModels.Shared;

namespace LearningPlatform.ViewModels.Teacher;

public class TeacherReviewItemViewModel
{
    public int ReviewId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public int RatingValue { get; set; }
    public string? WrittenReview { get; set; }
    /// <summary>Not Hidden | Hidden</summary>
    public string Status { get; set; } = "Not Hidden";
    public DateTime CreatedAt { get; set; }
}

public class TeacherReviewsViewModel
{
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public List<TeacherReviewItemViewModel> Reviews { get; set; } = new();
}

public class TeacherTransactionItemViewModel
{
    public int PaymentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string ReleaseType { get; set; } = "Progressive";
    public decimal GrossAmountEgp { get; set; }
    public decimal TeacherShareEgp { get; set; }
    /// <summary>Approved | Pending | Denied</summary>
    public string Status { get; set; } = "Approved";
    public DateTime? HoldExpires { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TeacherEarningsViewModel
{
    public decimal AvailableBalanceEgp { get; set; }
    public decimal OnHoldBalanceEgp { get; set; }
    public decimal TotalEarnedEgp { get; set; }
    public int TeacherSharePercent { get; set; } = 90;
    public List<TeacherTransactionItemViewModel> Transactions { get; set; } = new();
}

public class TeacherNotificationsViewModel
{
    public int UnreadCount { get; set; }
    public List<NotificationItemViewModel> Notifications { get; set; } = new();
}

public class TeacherProfileViewModel
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Second name is required.")]
    [StringLength(50)]
    [Display(Name = "Second name")]
    public string SecondName { get; set; } = string.Empty;

    [Range(20, 100, ErrorMessage = "Teacher age must be between 20 and 100.")]
    [Display(Name = "Age")]
    public int? Age { get; set; }

    [Range(0, 60, ErrorMessage = "Experience must be between 0 and 60 years.")]
    [Display(Name = "Years of experience")]
    public int? ExperienceYear { get; set; }

    [StringLength(100)]
    [Display(Name = "Degree / qualification")]
    public string? Degree { get; set; }

    [StringLength(100)]
    [Display(Name = "School")]
    public string? School { get; set; }

    public string Email { get; set; } = string.Empty;

    [Display(Name = "Profile picture")]
    public IFormFile? ProfilePictureFile { get; set; }

    public string? CurrentProfilePictureUrl { get; set; }

    [Display(Name = "Remove current profile picture")]
    public bool RemoveProfilePicture { get; set; }
}
