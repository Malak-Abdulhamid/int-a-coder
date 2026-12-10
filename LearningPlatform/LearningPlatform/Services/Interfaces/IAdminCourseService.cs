using LearningPlatform.ViewModels.Admin;

namespace LearningPlatform.Services.Interfaces;

public interface IAdminCourseService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();
    Task<PaidCourseApprovalQueueViewModel> GetApprovalQueueAsync();
    Task<CourseApprovalReviewViewModel?> GetApprovalReviewAsync(int courseId);
    Task<ServiceResult> ApproveCourseAsync(string adminUserId, int courseId);
    Task<CourseRejectionViewModel?> GetRejectCourseAsync(int courseId);
    Task<ServiceResult> RejectCourseAsync(string adminUserId, CourseRejectionViewModel model);
    Task<AdminCoursesLifecycleViewModel> GetCoursesLifecycleAsync(string? statusFilter);
    Task<ServiceResult> ArchiveCourseAsync(string adminUserId, int courseId);
    Task<ServiceResult> DeleteCourseAsync(string adminUserId, int courseId);
}
