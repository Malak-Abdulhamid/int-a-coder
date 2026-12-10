using LearningPlatform.ViewModels.Admin;

namespace LearningPlatform.Services.Interfaces;

public interface IAdminModerationService
{
    Task<AdminComplaintsQueueViewModel> GetComplaintsAsync(string? typeFilter, string? statusFilter);
    Task<ComplaintInvestigationViewModel?> GetComplaintInvestigationAsync(int ticketId);
    Task<ServiceResult> UpdateComplaintAsync(string adminUserId, ComplaintInvestigationViewModel model);
    Task<AdminReviewModerationViewModel> GetReviewsAsync(string? statusFilter);
    Task<ServiceResult> ModerateReviewAsync(string adminUserId, int reviewId, string action);
}
