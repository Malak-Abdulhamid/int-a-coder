using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ReviewsController : Controller
{
    private readonly IAdminModerationService _service;

    public ReviewsController(IAdminModerationService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(string status = "All")
        => View(await _service.GetReviewsAsync(status));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Moderate(int reviewId, string action)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.ModerateReviewAsync(adminUserId, reviewId, action);
        var nextStatus = string.Equals(action, "Hide", StringComparison.OrdinalIgnoreCase) ? "Hidden" : "Not Hidden";
        TempData["AlertType"] = res.Succeeded ? "success" : "error";
        TempData["AlertTitle"] = res.Succeeded ? $"Review #{reviewId} updated" : "Moderation failed";
        TempData["AlertMessage"] = res.Succeeded ? $"Review visibility set to {nextStatus}." : (res.ErrorMessage ?? "Error.");
        return RedirectToAction(nameof(Index));
    }
}
