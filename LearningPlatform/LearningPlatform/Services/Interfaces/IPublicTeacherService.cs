using LearningPlatform.ViewModels.Public;

namespace LearningPlatform.Services.Interfaces;

public interface IPublicTeacherService
{
    Task<TeachersIndexViewModel> GetTeachersDirectoryAsync(string? search, string? grade);
}
