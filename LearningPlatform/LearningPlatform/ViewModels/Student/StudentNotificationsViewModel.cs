using LearningPlatform.ViewModels.Shared;

namespace LearningPlatform.ViewModels.Student;

public class StudentNotificationsViewModel
{
    public int UnreadCount { get; set; }
    public List<NotificationItemViewModel> Notifications { get; set; } = new();
}
