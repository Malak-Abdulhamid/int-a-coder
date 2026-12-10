using LearningPlatform.ViewModels.Admin;

namespace LearningPlatform.Services.Interfaces;

public interface IAdminFinanceAndSystemService
{
    Task<AdminRefundRequestsViewModel> GetRefundRequestsAsync(string? statusFilter);
    Task<ServiceResult> DecideRefundAsync(string adminUserId, int refundRequestId, string decision, string? note);
    Task<AdminPaymentsViewModel> GetPaymentsAsync(string? statusFilter, string? searchReference);
    Task<AdminPayoutMonitoringViewModel> GetPayoutMonitoringAsync();
    Task<AdminUsersListViewModel> GetUsersAsync(string? roleFilter, string? search);
    Task<AdminUserDetailsViewModel?> GetUserDetailsAsync(string userId);
    Task<AdminNotificationsViewModel> GetNotificationsAsync(string userId);
    Task MarkAllNotificationsReadAsync(string userId);
    Task<AdminSettingsViewModel> GetSettingsAsync();
    Task<ServiceResult> UpdateSettingsAsync(string adminUserId, AdminSettingsViewModel model);
}
