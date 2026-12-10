using LearningPlatform.ViewModels.Student;

namespace LearningPlatform.Services.Interfaces;

public interface IStudentAssessmentService
{
    Task<LearningAccessResult<TakeQuizViewModel>> GetTakeQuizAsync(string userId, int quizId, string quizType);
    Task<ServiceResult> SubmitQuizAsync(string userId, TakeQuizViewModel model);
    Task<QuizResultViewModel?> GetQuizResultAsync(string userId, int attemptId);
    Task<LearningAccessResult<AssignmentSubmissionViewModel>> GetAssignmentAsync(string userId, int assignmentId);
    Task<ServiceResult> SubmitAssignmentAsync(string userId, AssignmentSubmissionViewModel model);
}
