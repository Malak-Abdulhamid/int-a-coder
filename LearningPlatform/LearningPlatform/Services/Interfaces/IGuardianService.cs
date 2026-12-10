using LearningPlatform.ViewModels.Guardian;

namespace LearningPlatform.Services.Interfaces;

public record GuardianAccessResult<T>(bool Allowed, T? Model);

public interface IGuardianService
{
    Task<GuardianDashboardViewModel> GetDashboardAsync(string userId);
    Task<LinkChildViewModel> GetLinkChildAsync(string userId);
    Task<ServiceResult> LinkChildAsync(string userId, LinkChildViewModel model);
    Task<GuardianAccessResult<ChildAcademicOverviewViewModel>> GetChildOverviewAsync(string userId, int studentId);
    Task<GuardianAccessResult<GuardianCoursesProgressViewModel>> GetCoursesProgressAsync(string userId, int? studentId);
    Task<GuardianAccessResult<GuardianGradesViewModel>> GetGradesAsync(string userId, int? studentId, string? filter);
    Task<GuardianNotificationsViewModel> GetNotificationsAsync(string userId);
    Task MarkAllNotificationsReadAsync(string userId);
    Task<GuardianProfileViewModel?> GetProfileAsync(string userId);
    Task<ServiceResult> UpdateProfileAsync(string userId, GuardianProfileViewModel model);
}
