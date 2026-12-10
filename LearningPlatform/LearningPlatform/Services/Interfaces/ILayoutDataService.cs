using System.Security.Claims;
using LearningPlatform.ViewModels.Shared;

namespace LearningPlatform.Services.Interfaces;

public record SidebarCounts(
    int UnreadNotifications = 0,
    int PendingGrading = 0,
    int PendingApprovals = 0,
    int OpenComplaints = 0,
    int PendingRefunds = 0);

public record LayoutUserData(
    string DisplayName,
    List<NotificationItemViewModel> Notifications,
    SidebarCounts SidebarCounts,
    string? AvatarUrl = null);

public interface ILayoutDataService
{
    Task<LayoutUserData> GetForUserAsync(ClaimsPrincipal user);
}
