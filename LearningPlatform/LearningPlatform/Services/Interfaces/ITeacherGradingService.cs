using LearningPlatform.ViewModels.Teacher;

namespace LearningPlatform.Services.Interfaces;

public interface ITeacherGradingService
{
    Task<AssignmentSubmissionsQueueViewModel> GetAssignmentSubmissionsAsync(string userId, string? statusFilter);
    Task<GradeAssignmentViewModel?> GetGradeAssignmentAsync(string userId, int submissionId);
    Task<ServiceResult> SaveAssignmentGradeAsync(string userId, GradeAssignmentViewModel model);
    Task<ManualQuizGradingViewModel?> GetManualQuizGradingAsync(string userId, int? attemptId);
    Task<ServiceResult> SaveManualQuizGradeAsync(string userId, ManualQuizGradingViewModel model);
}
