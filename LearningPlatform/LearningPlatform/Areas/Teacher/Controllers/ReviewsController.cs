using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class ReviewsController : Controller
{
    private readonly ITeacherAnalyticsAndAccountService _service;

    public ReviewsController(ITeacherAnalyticsAndAccountService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _service.GetReviewsAsync(userId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportDispute(int reviewId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.ReportReviewDisputeAsync(userId, reviewId);
        TempData["AlertType"] = res.Succeeded ? "info" : "error";
        TempData["AlertTitle"] = res.Succeeded ? "Moderation request sent" : "Request failed";
        TempData["AlertMessage"] = res.Succeeded
            ? $"Review #{reviewId} has been flagged for Admin moderation review."
            : (res.ErrorMessage ?? "Could not report dispute.");
        return RedirectToAction(nameof(Index));
    }
}
