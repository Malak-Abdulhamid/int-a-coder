using LearningPlatform.ViewModels.Teacher;

namespace LearningPlatform.Services.Interfaces;

public interface ITeacherCourseService
{
    Task<TeacherDashboardViewModel> GetDashboardAsync(string userId);
    Task<TeacherCoursesViewModel> GetCoursesAsync(string userId, string? statusFilter);
    Task<CourseManageViewModel?> GetCourseManageAsync(string userId, int courseId);
    Task<ServiceResult> CreateCourseAsync(string userId, CourseBasicsFormViewModel model);
    Task<CourseBasicsFormViewModel?> GetEditCourseAsync(string userId, int courseId);
    Task<ServiceResult> UpdateCourseAsync(string userId, CourseBasicsFormViewModel model);
    Task<CourseCurriculumViewModel?> GetCurriculumAsync(string userId, int courseId);
    Task<ServiceResult> AddModuleAsync(string userId, AddModuleInputViewModel model);
    Task<ServiceResult> DeleteModuleAsync(string userId, int moduleId);
    Task<CoursePricingApprovalViewModel?> GetPricingApprovalAsync(string userId, int courseId);
    Task<ServiceResult> SubmitPricingApprovalAsync(string userId, CoursePricingApprovalViewModel model);
}
