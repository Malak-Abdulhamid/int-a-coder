using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class NotificationsController : Controller
{
    private readonly IAdminFinanceAndSystemService _service;

    public NotificationsController(IAdminFinanceAndSystemService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _service.GetNotificationsAsync(userId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _service.MarkAllNotificationsReadAsync(userId);
        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "All caught up";
        TempData["AlertMessage"] = "All admin notifications marked as read.";
        return RedirectToAction(nameof(Index));
    }
}
