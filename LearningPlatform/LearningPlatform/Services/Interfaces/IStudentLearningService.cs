using LearningPlatform.ViewModels.Student;

namespace LearningPlatform.Services.Interfaces;

public record LearningAccessResult<T>(bool Allowed, bool NotFound, string? DenialReason, T? Model);

public interface IStudentLearningService
{
    Task<LearningAccessResult<ModuleOverviewViewModel>> GetModuleOverviewAsync(string userId, int moduleId);
    Task<LearningAccessResult<LessonPlayerViewModel>> GetLessonPlayerAsync(string userId, int lessonId);
    Task<ServiceResult> MarkVideoStartedAsync(string userId, int lessonId);
}
