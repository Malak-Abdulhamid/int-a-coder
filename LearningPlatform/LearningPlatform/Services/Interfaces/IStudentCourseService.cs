using LearningPlatform.ViewModels.Student;

namespace LearningPlatform.Services.Interfaces;

public record ServiceResult(bool Succeeded, string? ErrorMessage = null, int? CreatedId = null);

public record EnrollResult(string Status, string Message, int ModuleId, int CourseId, string? RedirectUrl = null);

public interface IStudentCourseService
{
    Task<StudentDashboardViewModel> GetDashboardAsync(string userId);
    Task<MyCoursesViewModel> GetMyCoursesAsync(string userId, string? statusFilter);
    Task<EnrollResult> EnrollFreeAsync(string userId, int moduleId);
}
