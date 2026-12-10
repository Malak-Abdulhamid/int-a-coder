using LearningPlatform.ViewModels.Teacher;

namespace LearningPlatform.Services.Interfaces;

public interface ITeacherAnalyticsAndAccountService
{
    Task<TeacherStudentsViewModel> GetStudentsAsync(string userId, string? search);
    Task<StudentPerformanceViewModel?> GetStudentPerformanceAsync(string userId, int studentId);
    Task<CourseAnalyticsViewModel?> GetCourseAnalyticsAsync(string userId, int? courseId);
    Task<TeacherReviewsViewModel> GetReviewsAsync(string userId);
    Task<ServiceResult> ReportReviewDisputeAsync(string userId, int reviewId);
    Task<TeacherEarningsViewModel> GetEarningsAsync(string userId);
    Task<TeacherNotificationsViewModel> GetNotificationsAsync(string userId);
    Task MarkAllNotificationsReadAsync(string userId);
    Task<TeacherProfileViewModel?> GetProfileAsync(string userId);
    Task<ServiceResult> UpdateProfileAsync(string userId, TeacherProfileViewModel model);
}
