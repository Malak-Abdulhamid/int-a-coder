using LearningPlatform.ViewModels.Teacher;

namespace LearningPlatform.Services.Interfaces;

public interface ITeacherContentService
{
    Task<LessonEditorViewModel?> GetLessonEditorAsync(string userId, int? lessonId, int moduleId);
    Task<ServiceResult> SaveLessonAsync(string userId, LessonEditorViewModel model);
    Task<ServiceResult> DeleteLessonAsync(string userId, int lessonId);
    Task<QuizBuilderViewModel?> GetQuizBuilderAsync(string userId, int? quizId, string quizType, int parentId);
    Task<ServiceResult> SaveQuizAsync(string userId, QuizBuilderViewModel model);
    Task<AssignmentEditorViewModel?> GetAssignmentEditorAsync(string userId, int? assignmentId, int lessonId);
    Task<ServiceResult> SaveAssignmentAsync(string userId, AssignmentEditorViewModel model);
}
