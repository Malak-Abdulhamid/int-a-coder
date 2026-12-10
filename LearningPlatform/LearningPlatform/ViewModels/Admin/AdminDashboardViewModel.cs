namespace LearningPlatform.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public int PendingCoursesCount { get; set; }
    public int OpenComplaintsCount { get; set; }
    public int PendingRefundsCount { get; set; }
    public int FlaggedReviewsCount { get; set; }
    public decimal PlatformRevenueEgp { get; set; }
    public decimal AvailableTeacherFundsEgp { get; set; }
    public decimal HeldTeacherFundsEgp { get; set; }
    public List<PaidCourseApprovalItemViewModel> PendingCourses { get; set; } = new();
    public List<AdminComplaintItemViewModel> RecentComplaints { get; set; } = new();
}
