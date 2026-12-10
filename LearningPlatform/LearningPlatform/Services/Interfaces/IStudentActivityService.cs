using LearningPlatform.ViewModels.Student;

namespace LearningPlatform.Services.Interfaces;

public interface IStudentActivityService
{
    Task<StudentProgressViewModel> GetProgressAsync(string userId);
    Task<StudentGradesViewModel> GetGradesAsync(string userId);
    Task<CourseReviewFormViewModel?> GetReviewFormAsync(string userId, int courseId);
    Task<ServiceResult> SaveReviewAsync(string userId, CourseReviewFormViewModel model);
    Task<StudentComplaintFormViewModel> GetComplaintFormAsync(string userId);
    Task<ServiceResult> CreateComplaintAsync(string userId, StudentComplaintFormViewModel model);
    Task<StudentNotificationsViewModel> GetNotificationsAsync(string userId);
    Task MarkAllNotificationsReadAsync(string userId);
    Task<StudentProfileViewModel?> GetProfileAsync(string userId);
    Task<ServiceResult> UpdateProfileAsync(string userId, StudentProfileViewModel model);
    Task<ServiceResult> ApproveGuardianLinkAsync(string userId, int guardianId);
    Task<ServiceResult> RejectGuardianLinkAsync(string userId, int guardianId);
}
