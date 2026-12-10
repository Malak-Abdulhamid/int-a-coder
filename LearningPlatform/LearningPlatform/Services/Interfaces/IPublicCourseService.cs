using LearningPlatform.ViewModels.Public;

namespace LearningPlatform.Services.Interfaces;

public interface IPublicCourseService
{
    Task<HomeViewModel> GetHomeViewModelAsync();
    Task<CourseCatalogViewModel> GetCatalogAsync(string? grade, string? term, string? search);
    Task<CourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, string? studentUserId = null);
}
