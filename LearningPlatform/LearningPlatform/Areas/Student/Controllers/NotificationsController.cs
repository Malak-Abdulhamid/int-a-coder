using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class NotificationsController : Controller
{
    private readonly IStudentActivityService _activityService;

    public NotificationsController(IStudentActivityService activityService) => _activityService = activityService;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _activityService.GetNotificationsAsync(userId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _activityService.MarkAllNotificationsReadAsync(userId);
        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "All caught up";
        TempData["AlertMessage"] = "All notifications have been marked as read.";
        return RedirectToAction(nameof(Index));
    }
}
